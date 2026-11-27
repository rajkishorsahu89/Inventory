using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Maintenance.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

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

    [HttpPost("schedules/{id:guid}/meter-reading")]
    public async Task<IActionResult> LogMeterReading(Guid id, [FromBody] LogMeterReadingRequest request, CancellationToken ct)
    {
        var newWoId = await _maintenance.LogMeterReading(id, request.ReadingValue, request.ReadingBy, _tenant.TenantId, ct);
        return Ok(new { triggeredWorkOrderId = newWoId });
    }

    [HttpGet("schedules/{id:guid}/meter-readings")]
    public async Task<IActionResult> GetMeterReadings(Guid id, CancellationToken ct)
        => Ok(await _maintenance.GetMeterReadings(id, ct));

    [HttpGet("work-orders/{id:guid}/parts")]
    public async Task<IActionResult> GetPartLines(Guid id, CancellationToken ct)
        => Ok(await _maintenance.GetPartLines(id, ct));

    [HttpPost("work-orders/{id:guid}/parts")]
    public async Task<IActionResult> AddPartLine(Guid id, [FromBody] AddPartLineRequest request, CancellationToken ct)
        => Ok(new { id = await _maintenance.AddPartLine(id, _tenant.TenantId, request, ct) });

    [HttpDelete("work-orders/{id:guid}/parts/{lineId:guid}")]
    public async Task<IActionResult> RemovePartLine(Guid id, Guid lineId, CancellationToken ct)
    {
        await _maintenance.RemovePartLine(lineId, ct);
        return NoContent();
    }

    [HttpPost("work-orders/{id:guid}/parts/{lineId:guid}/issue")]
    public async Task<IActionResult> IssueParts(Guid id, Guid lineId, CancellationToken ct)
    {
        var userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        var userName = User.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
        await _maintenance.IssueParts(id, lineId, userId, userName, _tenant.TenantId, ct);
        return NoContent();
    }

    [HttpGet("reports/costs")]
    public async Task<IActionResult> GetCostReport([FromQuery] int? year, CancellationToken ct)
        => Ok(await _maintenance.GetCostReport(year ?? DateTime.UtcNow.Year, _tenant.TenantId, ct));
}

public record UpdateStatusRequest(string Status, string? Notes, decimal? ActualCost = null);
public record LogMeterReadingRequest(decimal ReadingValue, string? ReadingBy);
