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
            foreach (var line in wo.Lines)
            {
                var remaining = line.RequiredQty - line.IssuedQty;
                if (remaining > 0)
                    try { await _inventory.AdjustStock(line.ComponentProductId, new AdjustStockRequest("Out", (int)remaining, $"Consumed by {wo.WoNumber}"), ct); }
                    catch { }
            }

            var bom = await _production.GetBom(wo.BomId, ct);
            if (bom is not null)
            {
                try { await _inventory.AdjustStock(bom.ProductId, new AdjustStockRequest("In", (int)request.ActualQty, $"Produced by {wo.WoNumber}"), ct); }
                catch { }
            }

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
        try { await _inventory.AdjustStock(request.ComponentProductId, new AdjustStockRequest("Out", (int)request.Qty, $"Issued to work order"), ct); }
        catch { }
        return NoContent();
    }

    [HttpPatch("work-orders/{id:guid}/progress")]
    public async Task<IActionResult> UpdateWorkOrderProgress(Guid id, [FromBody] UpdateWorkOrderProgressRequest request, CancellationToken ct)
    {
        await _production.UpdateWorkOrderProgress(id, request, ct);
        return NoContent();
    }

    // Work Centers

    [HttpGet("work-centers")]
    public async Task<IActionResult> GetWorkCenters(CancellationToken ct) => Ok(await _production.GetWorkCenters(ct));

    [HttpPost("work-centers")]
    [RequirePermission("Production.Manage")]
    public async Task<IActionResult> CreateWorkCenter([FromBody] CreateWorkCenterRequest request, CancellationToken ct)
        => Ok(new { id = await _production.CreateWorkCenter(_tenant.TenantId, request, ct) });

    [HttpPut("work-centers/{id:guid}")]
    [RequirePermission("Production.Manage")]
    public async Task<IActionResult> UpdateWorkCenter(Guid id, [FromBody] CreateWorkCenterRequest request, CancellationToken ct)
    {
        await _production.UpdateWorkCenter(id, request, ct);
        return NoContent();
    }

    [HttpPost("work-centers/{id:guid}/toggle")]
    [RequirePermission("Production.Manage")]
    public async Task<IActionResult> ToggleWorkCenter(Guid id, CancellationToken ct)
    {
        await _production.ToggleWorkCenter(id, ct);
        return NoContent();
    }

    [HttpDelete("work-centers/{id:guid}")]
    [RequirePermission("Production.Manage")]
    public async Task<IActionResult> DeleteWorkCenter(Guid id, CancellationToken ct)
    {
        await _production.DeleteWorkCenter(id, ct);
        return NoContent();
    }

    // Operations

    [HttpGet("work-orders/{woId:guid}/operations")]
    public async Task<IActionResult> GetWorkOrderOperations(Guid woId, CancellationToken ct)
        => Ok(await _production.GetWorkOrderOperations(woId, ct));

    [HttpPost("work-orders/{woId:guid}/operations")]
    [RequirePermission("Production.Manage")]
    public async Task<IActionResult> AddWorkOrderOperation(Guid woId, [FromBody] AddWorkOrderOperationRequest request, CancellationToken ct)
        => Ok(new { id = await _production.AddWorkOrderOperation(woId, _tenant.TenantId, request, ct) });

    [HttpPost("work-orders/{woId:guid}/operations/{operationId:guid}/complete")]
    [RequirePermission("Production.Manage")]
    public async Task<IActionResult> CompleteOperation(Guid woId, Guid operationId, [FromBody] CompleteOperationRequest request, CancellationToken ct)
    {
        await _production.CompleteWorkOrderOperation(woId, operationId, request, ct);
        return NoContent();
    }

    [HttpDelete("work-orders/{woId:guid}/operations/{operationId:guid}")]
    [RequirePermission("Production.Manage")]
    public async Task<IActionResult> DeleteOperation(Guid woId, Guid operationId, CancellationToken ct)
    {
        await _production.DeleteWorkOrderOperation(woId, operationId, ct);
        return NoContent();
    }

    // Scrap / Rework

    [HttpGet("work-orders/{woId:guid}/scraps")]
    public async Task<IActionResult> GetWorkOrderScraps(Guid woId, CancellationToken ct)
        => Ok(await _production.GetWorkOrderScraps(woId, ct));

    [HttpPost("work-orders/{woId:guid}/scraps")]
    [RequirePermission("Production.Manage")]
    public async Task<IActionResult> RecordScrap(Guid woId, [FromBody] RecordScrapRequest request, CancellationToken ct)
    {
        await _production.RecordScrap(woId, _tenant.TenantId, request, ct);
        return NoContent();
    }

    // MRP

    [HttpGet("mrp/suggestions")]
    public async Task<IActionResult> RunMrp(CancellationToken ct)
        => Ok(await _production.RunMrp(_tenant.TenantId, ct));

    // Capacity

    [HttpGet("capacity")]
    public async Task<IActionResult> GetCapacityReport(CancellationToken ct)
        => Ok(await _production.GetCapacityReport(ct));
}
