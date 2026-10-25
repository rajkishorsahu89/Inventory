using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Activity;
using ERP.Platform.Authorization;
using ERP.Platform.Organisations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/activity")]
[Authorize]
[RequireModule("HR")]
public class ActivityController : ControllerBase
{
    private readonly IActivityService _activity;
    private readonly IOrganisationActivitySettingsService _settings;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserContext _currentUser;

    public ActivityController(
        IActivityService activity,
        IOrganisationActivitySettingsService settings,
        ITenantContext tenant,
        ICurrentUserContext currentUser)
    {
        _activity = activity;
        _settings = settings;
        _tenant = tenant;
        _currentUser = currentUser;
    }

    // Called every 60s by the Angular heartbeat service
    [HttpPost("heartbeat")]
    public async Task<IActionResult> Heartbeat([FromBody] HeartbeatRequest body, CancellationToken ct)
    {
        var s = await _settings.Get(_tenant.TenantId, ct);
        if (s is null || !s.ActivityMonitoringEnabled) return NoContent(); // silently ignore when disabled

        // Resolve employeeId from UserId (employees have a UserId link)
        var emp = await ResolveEmployeeIdAsync(ct);
        if (emp is null) return NoContent();

        await _activity.RecordHeartbeatAsync(_tenant.TenantId, emp.Value, body.IsActive, body.PageRoute, body.AppName, body.WindowTitle, ct);
        return NoContent();
    }

    // Admin / HR Manager — all employees live dashboard
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var s = await _settings.Get(_tenant.TenantId, ct);
        if (s is null || !s.ActivityMonitoringEnabled)
            return Ok(new { enabled = false, employees = Array.Empty<object>() });

        var data = await _activity.GetLiveDashboardAsync(_tenant.TenantId, ct);
        return Ok(new { enabled = true, employees = data });
    }

    // Employee self-view — own last 30 days
    [HttpGet("my")]
    public async Task<IActionResult> My(CancellationToken ct)
    {
        var s = await _settings.Get(_tenant.TenantId, ct);
        if (s is null || !s.ActivityMonitoringEnabled)
            return Ok(new { enabled = false, records = Array.Empty<object>() });

        var emp = await ResolveEmployeeIdAsync(ct);
        if (emp is null) return Ok(new { enabled = true, records = Array.Empty<object>() });

        var data = await _activity.GetMyActivityAsync(_tenant.TenantId, emp.Value, ct);
        var appActivities = await _activity.GetMyAppActivitiesAsync(_tenant.TenantId, emp.Value, ct);
        return Ok(new { enabled = true, records = data, appActivitiesToday = appActivities });
    }

    // Admin detail view — one employee's live status + 30-day history
    [HttpGet("{employeeId:guid}")]
    public async Task<IActionResult> EmployeeDetail(Guid employeeId, CancellationToken ct)
    {
        var data = await _activity.GetEmployeeDetailAsync(_tenant.TenantId, employeeId, ct);
        if (data is null) return NotFound();
        return Ok(data);
    }

    // Employee self-view — per-app breakdown for a specific day
    [HttpGet("my/day/{date}")]
    public async Task<IActionResult> MyDayDetail(string date, CancellationToken ct)
    {
        var s = await _settings.Get(_tenant.TenantId, ct);
        if (s is null || !s.ActivityMonitoringEnabled) return NotFound();

        var emp = await ResolveEmployeeIdAsync(ct);
        if (emp is null) return NotFound();

        if (!DateTime.TryParse(date, out var parsedDate)) return BadRequest("Invalid date format");

        var result = await _activity.GetMyDayDetailAsync(_tenant.TenantId, emp.Value, parsedDate, ct);
        return Ok(result);
    }

    // ActivityWatch desktop sync — accepts AFK event batches from the aw-sync.ps1 script
    [HttpPost("aw-sync")]
    public async Task<IActionResult> AwSync([FromBody] AwSyncRequest body, CancellationToken ct)
    {
        var s = await _settings.Get(_tenant.TenantId, ct);
        if (s is null || !s.ActivityMonitoringEnabled) return NoContent();

        var emp = await ResolveEmployeeIdAsync(ct);
        if (emp is null) return NoContent();

        await _activity.BulkSyncAwEventsAsync(_tenant.TenantId, emp.Value, body.Events, ct);
        return Ok(new { synced = body.Events.Length });
    }

    private Task<Guid?> ResolveEmployeeIdAsync(CancellationToken ct)
        => _activity.ResolveEmployeeByUserIdAsync(_tenant.TenantId, _currentUser.UserId, ct);
}
