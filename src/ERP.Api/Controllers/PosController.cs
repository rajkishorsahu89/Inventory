using ERP.BuildingBlocks.MultiTenancy;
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
public class PosController : ControllerBase
{
    private readonly IPosService _pos;
    private readonly ITenantContext _tenant;
    private readonly IInventoryService _inventory;
    private readonly ISalesService _sales;

    public PosController(IPosService pos, ITenantContext tenant, IInventoryService inventory, ISalesService sales)
    {
        _pos = pos;
        _tenant = tenant;
        _inventory = inventory;
        _sales = sales;
    }

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts(CancellationToken ct)
    {
        var products = await _inventory.GetAll(ct);
        return Ok(products
            .Where(p => p.IsActive)
            .Select(p => new { p.Id, p.Name, sku = p.Sku, unitPrice = p.UnitPrice, currentStock = p.CurrentStock, p.Unit })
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
        var id = await _pos.CreateSale(_tenant.TenantId, request, ct);

        // Best-effort: deduct inventory for lines that have a known product ID (autocomplete selections).
        // Failures do not roll back the recorded sale.
        foreach (var line in request.Lines.Where(l => l.ProductId.HasValue))
        {
            try
            {
                await _inventory.AdjustStock(
                    line.ProductId!.Value,
                    new AdjustStockRequest("Sale", line.Quantity, $"POS sale {id:N}"),
                    ct);
            }
            catch { /* best-effort */ }
        }

        return Ok(new { id });
    }

    [HttpPost("sales/{id:guid}/void")]
    public async Task<IActionResult> VoidSale(Guid id, CancellationToken ct)
    {
        await _pos.VoidSale(id, ct);
        return NoContent();
    }

    [HttpGet("reports")]
    public async Task<IActionResult> GetReports(
        [FromQuery] int? days,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct = default)
        => Ok(await _pos.GetReports(days, from, to, ct));

    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(CancellationToken ct)
    {
        var (posCustomers, salesCustomers) = (
            await _pos.GetCustomers(ct),
            await _sales.GetCustomers(ct).ContinueWith(t => t.IsCompletedSuccessfully ? t.Result : (IReadOnlyList<CustomerDto>)[]));

        // Merge: Sales-module customers take precedence (richer data); POS-only customers fill the rest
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
