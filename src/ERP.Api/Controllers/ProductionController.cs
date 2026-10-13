using ERP.BuildingBlocks.MultiTenancy;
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
public class ProductionController : ControllerBase
{
    private readonly IProductionService _production;
    private readonly IInventoryService _inventory;
    private readonly ITenantContext _tenant;

    public ProductionController(IProductionService production, IInventoryService inventory, ITenantContext tenant)
    {
        _production = production;
        _inventory = inventory;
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

    [HttpPost("work-orders/{id:guid}/complete")]
    public async Task<IActionResult> CompleteWorkOrder(Guid id, [FromBody] CompleteWorkOrderRequest request, CancellationToken ct)
    {
        var wo = await _production.GetWorkOrder(id, ct);
        await _production.CompleteWorkOrder(id, request, ct);

        // Deduct consumed components from inventory (best-effort — skip if product not found)
        if (wo is not null)
        {
            foreach (var line in wo.Lines)
            {
                try
                {
                    await _inventory.AdjustStock(line.ComponentProductId,
                        new AdjustStockRequest("Out", (int)line.RequiredQty, $"Consumed by work order {wo.WoNumber}"), ct);
                }
                catch { /* component may not exist in inventory — skip */ }
            }
        }

        return NoContent();
    }

    [HttpPost("work-orders/{id:guid}/cancel")]
    public async Task<IActionResult> CancelWorkOrder(Guid id, CancellationToken ct)
    {
        await _production.CancelWorkOrder(id, ct);
        return NoContent();
    }
}
