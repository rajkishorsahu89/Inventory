using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Finance.Application;
using ERP.Modules.Inventory.Application;
using ERP.Modules.Pos.Application;
using ERP.Modules.Sales.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/pos")]
[Authorize]
[RequireModule("POS")]
[RequirePermission("Pos.View")]
public class PosController : ControllerBase
{
    private readonly IPosService _pos;
    private readonly ITenantContext _tenant;
    private readonly IInventoryService _inventory;
    private readonly ISalesService _sales;
    private readonly IFinanceService _finance;

    public PosController(IPosService pos, ITenantContext tenant, IInventoryService inventory, ISalesService sales, IFinanceService finance)
    {
        _pos = pos;
        _tenant = tenant;
        _inventory = inventory;
        _sales = sales;
        _finance = finance;
    }

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts(CancellationToken ct)
    {
        var products = await _inventory.GetAll(ct);
        var variantGroups = await _inventory.GetVariantGroups(ct);
        var groupByProduct = variantGroups.ToDictionary(g => g.ProductId);

        return Ok(products
            .Where(p => p.IsActive)
            .Select(p =>
            {
                var group = groupByProduct.GetValueOrDefault(p.Id);
                var variants = group?.Variants
                    .Where(v => v.IsActive)
                    .Select(v => new
                    {
                        v.Id, v.Sku,
                        attributeValues = v.AttributeValues,
                        unitPrice = v.UnitPrice ?? p.UnitPrice,
                        v.CurrentStock,
                    }).ToList();
                return new
                {
                    p.Id, p.Name, sku = p.Sku, unitPrice = p.UnitPrice,
                    currentStock = p.CurrentStock, reorderLevel = p.ReorderLevel,
                    p.Unit, imageUrl = p.ImageUrl, category = p.Category,
                    taxRatePercent = p.TaxRatePercent,
                    variants = (variants?.Count ?? 0) > 0 ? variants : null,
                };
            })
            .OrderBy(p => p.Name));
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken ct)
        => Ok(await _pos.GetDashboard(ct));

    [HttpGet("sales")]
    public async Task<IActionResult> GetSales([FromQuery] int? year, [FromQuery] int? month, CancellationToken ct)
        => Ok(await _pos.GetSales(year, month, ct));

    [HttpGet("sales/{id:guid}")]
    public async Task<IActionResult> GetSale(Guid id, CancellationToken ct)
    {
        var sale = await _pos.GetSale(id, ct);
        return sale is null ? NotFound() : Ok(sale);
    }

    [HttpPost("sales")]
    public async Task<IActionResult> CreateSale([FromBody] CreatePosSaleRequest request, CancellationToken ct)
    {
        var result = await _pos.CreateSale(_tenant.TenantId, request, ct);

        // Best-effort: deduct inventory for lines with a known product ID
        foreach (var line in request.Lines.Where(l => l.ProductId.HasValue))
        {
            try
            {
                await _inventory.AdjustStock(
                    line.ProductId!.Value,
                    new AdjustStockRequest("Sale", line.Quantity, $"POS sale {result.Id:N}"),
                    ct);
            }
            catch { /* best-effort */ }
        }

        // Auto-post to Finance: DR Cash/Bank (Asset), CR Sales Revenue (Revenue)
        var subTotal = request.Lines.Sum(l => l.Quantity * l.UnitPrice * (1 - l.DiscountPct / 100m));
        var totalAmount = subTotal - request.DiscountAmount + request.TaxAmount;
        if (totalAmount > 0)
            _ = _finance.TryPostAutoJournalAsync(_tenant.TenantId,
                $"POS sale — {result.ReceiptNumber}",
                result.ReceiptNumber,
                [new AutoJournalLine("Asset", totalAmount, 0), new AutoJournalLine("Revenue", 0, totalAmount)],
                ct);

        return Ok(new { id = result.Id, receiptNumber = result.ReceiptNumber });
    }

    [HttpPost("sales/{id:guid}/void")]
    public async Task<IActionResult> VoidSale(Guid id, CancellationToken ct)
    {
        await _pos.VoidSale(id, ct);
        return NoContent();
    }

    [HttpPost("sales/{id:guid}/return")]
    public async Task<IActionResult> ReturnSale(Guid id, [FromBody] ReturnSaleApiRequest request, CancellationToken ct)
    {
        var createRequest = new CreateReturnRequest(
            id,
            request.Lines.Select(l => new ReturnLineRequest(l.SaleLineId, l.ReturnQty)).ToList(),
            request.Reason ?? string.Empty);

        var returnId = await _pos.ReturnSale(_tenant.TenantId, createRequest, ct);

        // Best-effort: restore inventory for returned items (look up by SKU)
        var original = await _pos.GetSale(id, ct);
        if (original is not null)
        {
            var allProducts = await _inventory.GetAll(ct);
            var skuMap = allProducts.ToDictionary(p => p.Sku, StringComparer.OrdinalIgnoreCase);
            foreach (var rl in request.Lines)
            {
                var origLine = original.Lines.FirstOrDefault(l => l.Id == rl.SaleLineId);
                if (origLine is null) continue;
                if (!skuMap.TryGetValue(origLine.ProductCode, out var prod)) continue;
                try { await _inventory.AdjustStock(prod.Id, new AdjustStockRequest("Return", rl.ReturnQty, $"POS return {returnId:N}"), ct); }
                catch { /* best-effort */ }
            }
        }

        return Ok(new { id = returnId });
    }

    [HttpGet("reports")]
    public async Task<IActionResult> GetReports(
        [FromQuery] int? days,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct = default)
        => Ok(await _pos.GetReports(days, from, to, ct));

    [HttpGet("reports/gst")]
    public async Task<IActionResult> GetGstSummary([FromQuery] int? year, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
        => Ok(await _pos.GetGstSummary(year, from, to, ct));

    [HttpGet("customers/loyalty")]
    public async Task<IActionResult> GetCustomerLoyalty([FromQuery] string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return BadRequest("name is required");
        var loyalty = await _pos.GetCustomerLoyalty(name, ct);
        return loyalty is null ? NotFound() : Ok(loyalty);
    }

    [HttpGet("shift-close")]
    public async Task<IActionResult> GetShiftClose([FromQuery] DateTime? date, CancellationToken ct)
        => Ok(await _pos.GetShiftClose(date, ct));

    [HttpPost("shift-close")]
    public async Task<IActionResult> SaveShiftClose([FromBody] SaveShiftCloseRequest request, CancellationToken ct)
    {
        var closedBy = ((User.FindFirst("given_name")?.Value ?? "") + " " + (User.FindFirst("family_name")?.Value ?? "")).Trim();
        if (string.IsNullOrEmpty(closedBy)) closedBy = User.Identity?.Name ?? "Unknown";
        var id = await _pos.SaveShiftClose(_tenant.TenantId, closedBy, request, ct);
        return Ok(id);
    }

    [HttpGet("shift-close/history")]
    public async Task<IActionResult> GetShiftCloseHistory([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int limit = 30, CancellationToken ct = default)
        => Ok(await _pos.GetShiftCloseHistory(from, to, limit, ct));

    [HttpGet("reports/profit-loss")]
    public async Task<IActionResult> GetProfitLoss([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var f = from ?? DateTime.UtcNow.AddDays(-29).Date;
        var t = to ?? DateTime.UtcNow.Date;
        return Ok(await _pos.GetProfitLoss(f, t, ct));
    }

    // ── Discount rules ────────────────────────────────────────────────────────

    [HttpGet("discount-rules")]
    public async Task<IActionResult> GetDiscountRules(CancellationToken ct)
        => Ok(await _pos.GetDiscountRules(ct));

    [HttpGet("discount-rules/applicable")]
    public async Task<IActionResult> GetApplicableDiscounts([FromQuery] string[] categories, [FromQuery] decimal cartValue, CancellationToken ct)
        => Ok(await _pos.GetApplicableDiscounts(_tenant.TenantId, categories, cartValue, ct));

    [HttpPost("discount-rules")]
    [RequirePermission("Pos.Manage")]
    public async Task<IActionResult> CreateDiscountRule([FromBody] SaveDiscountRuleRequest request, CancellationToken ct)
        => Ok(new { id = await _pos.CreateDiscountRule(_tenant.TenantId, request, ct) });

    [HttpPut("discount-rules/{id:guid}")]
    [RequirePermission("Pos.Manage")]
    public async Task<IActionResult> UpdateDiscountRule(Guid id, [FromBody] SaveDiscountRuleRequest request, CancellationToken ct)
    {
        await _pos.UpdateDiscountRule(id, _tenant.TenantId, request, ct);
        return NoContent();
    }

    [HttpDelete("discount-rules/{id:guid}")]
    [RequirePermission("Pos.Manage")]
    public async Task<IActionResult> DeleteDiscountRule(Guid id, CancellationToken ct)
    {
        await _pos.DeleteDiscountRule(id, _tenant.TenantId, ct);
        return NoContent();
    }

    // ── Hardware settings ─────────────────────────────────────────────────────

    [HttpGet("settings/hardware")]
    public async Task<IActionResult> GetHardwareSettings(CancellationToken ct)
        => Ok(await _pos.GetHardwareSettings(_tenant.TenantId, ct));

    [HttpPut("settings/hardware")]
    [RequirePermission("Pos.Manage")]
    public async Task<IActionResult> SaveHardwareSettings([FromBody] SaveHardwareSettingsRequest request, CancellationToken ct)
    {
        await _pos.SaveHardwareSettings(_tenant.TenantId, request, ct);
        return NoContent();
    }

    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(CancellationToken ct)
    {
        var (posCustomers, salesCustomers) = (
            await _pos.GetCustomers(ct),
            await _sales.GetCustomers(ct).ContinueWith(t => t.IsCompletedSuccessfully ? t.Result : (IReadOnlyList<CustomerDto>)[]));

        var merged = salesCustomers
            .Select(c => new PosCustomerDto(c.Name, c.Phone, c.Address))
            .ToList();

        var salesNames = merged.Select(c => c.Name.ToLowerInvariant()).ToHashSet();
        foreach (var c in posCustomers)
            if (!salesNames.Contains(c.Name.ToLowerInvariant()))
                merged.Add(c);

        return Ok(merged.OrderBy(c => c.Name));
    }
}

public record ReturnSaleApiRequest(List<ReturnLineDtoApi> Lines, string? Reason);
public record ReturnLineDtoApi(Guid SaleLineId, int ReturnQty);
