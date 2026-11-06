using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Maintenance.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/maintenance")]
[Authorize]
[RequireModule("MAINTENANCE")]
[RequirePermission("Maintenance.View")]
public class MaintenanceController : ControllerBase
{
    private readonly IMaintenanceService _maintenance;
    private readonly ITenantContext _tenant;

    public MaintenanceController(IMaintenanceService maintenance, ITenantContext tenant)
    {
        _maintenance = maintenance;
        _tenant = tenant;
    }

    [HttpGet("schedules")]
    public async Task<IActionResult> GetSchedules(CancellationToken ct)
        => Ok(await _maintenance.GetSchedules(ct));

    [HttpPost("schedules")]
    public async Task<IActionResult> CreateSchedule([FromBody] CreateScheduleRequest request, CancellationToken ct)
        => Ok(new { id = await _maintenance.CreateSchedule(_tenant.TenantId, request, ct) });

    [HttpPut("schedules/{id:guid}")]
    public async Task<IActionResult> UpdateSchedule(Guid id, [FromBody] UpdateScheduleRequest request, CancellationToken ct)
    {
        await _maintenance.UpdateSchedule(id, request, ct);
        return NoContent();
    }

    [HttpPost("schedules/{id:guid}/toggle")]
    public async Task<IActionResult> ToggleSchedule(Guid id, CancellationToken ct)
    {
        await _maintenance.ToggleSchedule(id, ct);
        return NoContent();
    }

    [HttpDelete("schedules/{id:guid}")]
    public async Task<IActionResult> DeleteSchedule(Guid id, CancellationToken ct)
    {
        await _maintenance.DeleteSchedule(id, ct);
        return NoContent();
    }

    [HttpGet("work-orders")]
    public async Task<IActionResult> GetWorkOrders([FromQuery] string? status, CancellationToken ct)
        => Ok(await _maintenance.GetWorkOrders(status, ct));

    [HttpGet("work-orders/by-asset/{assetId:guid}")]
    public async Task<IActionResult> GetWorkOrdersByAsset(Guid assetId, CancellationToken ct)
        => Ok(await _maintenance.GetWorkOrdersByAsset(assetId, ct));

    [HttpGet("work-orders/{id:guid}")]
    public async Task<IActionResult> GetWorkOrder(Guid id, CancellationToken ct)
    {
        var wo = await _maintenance.GetWorkOrder(id, ct);
        return wo is null ? NotFound() : Ok(wo);
    }

    [HttpPost("work-orders")]
    public async Task<IActionResult> CreateWorkOrder([FromBody] CreateWorkOrderRequest request, CancellationToken ct)
        => Ok(new { id = await _maintenance.CreateWorkOrder(_tenant.TenantId, request, ct) });

    [HttpPost("work-orders/{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateStatusRequest request, CancellationToken ct)
    {
        await _maintenance.UpdateWorkOrderStatus(id, request.Status, request.Notes, request.ActualCost, ct);
        return NoContent();
    }

    [HttpPost("schedules/{id:guid}/generate")]
    public async Task<IActionResult> GenerateWorkOrder(Guid id, CancellationToken ct)
        => Ok(new { id = await _maintenance.GenerateWorkOrderFromSchedule(id, ct) });

    [HttpPost("schedules/{id:guid}/generate-po")]
    public async Task<IActionResult> GeneratePo(Guid id, [FromBody] GeneratePoRequest request, CancellationToken ct)
        => Ok(new { id = await _maintenance.GeneratePurchaseOrder(id, _tenant.TenantId, request.SupplierId, request.SupplierName, request.ExpectedDate, request.Notes, ct) });
}

public record UpdateStatusRequest(string Status, string? Notes, decimal? ActualCost = null);
