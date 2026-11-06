using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Finance.Application;
using ERP.Modules.Inventory.Application;
using ERP.Modules.Production.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/production")]
[Authorize]
[RequireModule("PRODUCTION")]
[RequirePermission("Production.View")]
public class ProductionController : ControllerBase
{
    private readonly IProductionService _production;
    private readonly IInventoryService _inventory;
    private readonly IFinanceService _finance;
    private readonly ITenantContext _tenant;

    public ProductionController(IProductionService production, IInventoryService inventory, IFinanceService finance, ITenantContext tenant)
    {
        _production = production;
        _inventory = inventory;
        _finance = finance;
        _tenant = tenant;
    }

    // BOMs

    [HttpGet("boms")]
    public async Task<IActionResult> GetBoms(CancellationToken ct) => Ok(await _production.GetBoms(ct));

    [HttpGet("boms/{id:guid}")]
    public async Task<IActionResult> GetBom(Guid id, CancellationToken ct)
    {
        var bom = await _production.GetBom(id, ct);
        return bom is null ? NotFound() : Ok(bom);
    }

    [HttpPost("boms")]
    public async Task<IActionResult> CreateBom([FromBody] CreateBomRequest request, CancellationToken ct)
        => Ok(new { id = await _production.CreateBom(_tenant.TenantId, request, ct) });

    [HttpPut("boms/{id:guid}")]
    public async Task<IActionResult> UpdateBom(Guid id, [FromBody] UpdateBomRequest request, CancellationToken ct)
    {
        await _production.UpdateBom(id, request, ct);
        return NoContent();
    }

    [HttpPost("boms/{id:guid}/toggle")]
    public async Task<IActionResult> ToggleBom(Guid id, CancellationToken ct)
    {
        await _production.ToggleBom(id, ct);
        return NoContent();
    }

    // Work Orders

    [HttpGet("work-orders")]
    public async Task<IActionResult> GetWorkOrders(CancellationToken ct) => Ok(await _production.GetWorkOrders(ct));

    [HttpGet("work-orders/{id:guid}")]
    public async Task<IActionResult> GetWorkOrder(Guid id, CancellationToken ct)
    {
        var wo = await _production.GetWorkOrder(id, ct);
        return wo is null ? NotFound() : Ok(wo);
    }

    [HttpPost("work-orders")]
    public async Task<IActionResult> CreateWorkOrder([FromBody] CreateWorkOrderRequest request, CancellationToken ct)
        => Ok(new { id = await _production.CreateWorkOrder(_tenant.TenantId, request, ct) });

    [HttpPost("work-orders/{id:guid}/start")]
    public async Task<IActionResult> StartWorkOrder(Guid id, CancellationToken ct)
    {
        await _production.StartWorkOrder(id, ct);
        return NoContent();
    }

    [HttpPost("work-orders/{id:guid}/hold")]
    public async Task<IActionResult> HoldWorkOrder(Guid id, CancellationToken ct)
    {
        await _production.HoldWorkOrder(id, ct);
        return NoContent();
    }

    [HttpPost("work-orders/{id:guid}/resume")]
    public async Task<IActionResult> ResumeWorkOrder(Guid id, CancellationToken ct)
    {
        await _production.ResumeWorkOrder(id, ct);
        return NoContent();
    }

    [HttpPost("work-orders/{id:guid}/complete")]
    public async Task<IActionResult> CompleteWorkOrder(Guid id, [FromBody] CompleteWorkOrderRequest request, CancellationToken ct)
    {
        var wo = await _production.GetWorkOrder(id, ct);
        await _production.CompleteWorkOrder(id, request, ct);

        if (wo is not null)
        {
            // Deduct only the un-issued portion of each component (issued materials were already deducted at issue time)
            foreach (var line in wo.Lines)
            {
                var remaining = line.RequiredQty - line.IssuedQty;
                if (remaining > 0)
                    try { await _inventory.AdjustStock(line.ComponentProductId, new AdjustStockRequest("Out", (int)remaining, $"Consumed by {wo.WoNumber}"), ct); }
                    catch { }
            }

            // Add finished goods to inventory
            var bom = await _production.GetBom(wo.BomId, ct);
            if (bom is not null)
            {
                try { await _inventory.AdjustStock(bom.ProductId, new AdjustStockRequest("In", (int)request.ActualQty, $"Produced by {wo.WoNumber}"), ct); }
                catch { }
            }

            // Finance: DR Asset (finished goods), CR Expense (manufacturing cost) — use actual production cost
            var totalCost = wo.LabourCost + wo.MaterialCost;
            if (totalCost > 0)
                _ = _finance.TryPostAutoJournalAsync(_tenant.TenantId,
                    $"Production completed — {wo.WoNumber}",
                    wo.WoNumber,
                    [new AutoJournalLine("Asset", totalCost, 0), new AutoJournalLine("Expense", 0, totalCost)],
                    ct);
        }

        return NoContent();
    }

    [HttpPost("work-orders/{id:guid}/cancel")]
    public async Task<IActionResult> CancelWorkOrder(Guid id, CancellationToken ct)
    {
        await _production.CancelWorkOrder(id, ct);
        return NoContent();
    }

    [HttpPatch("work-orders/{id:guid}/costs")]
    public async Task<IActionResult> UpdateWorkOrderCosts(Guid id, [FromBody] UpdateWorkOrderCostsRequest request, CancellationToken ct)
    {
        await _production.UpdateWorkOrderCosts(id, request, ct);
        return NoContent();
    }

    [HttpPost("work-orders/{id:guid}/issue")]
    public async Task<IActionResult> IssueMaterials(Guid id, [FromBody] IssueWorkOrderMaterialsRequest request, CancellationToken ct)
    {
        await _production.IssueMaterials(id, request, ct);
        // Deduct issued qty from inventory
        try { await _inventory.AdjustStock(request.ComponentProductId, new AdjustStockRequest("Out", (int)request.Qty, $"Issued to work order"), ct); }
        catch { }
        return NoContent();
    }
}
