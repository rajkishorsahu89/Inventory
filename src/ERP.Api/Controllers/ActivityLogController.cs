using ERP.Api.Reports;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Audit;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Read-only view of TenantActivityLog for the logged-in org — "who did this"
// inside their own org, as opposed to AuditLogController's platform-staff-only
// cross-tenant log. Gated by [RequirePermission("User.Manage")], same reasoning
// as RolesController: this is org-admin surface, and reusing the permission
// avoids backfilling a new one onto existing orgs' Admin role.
[ApiController]
[Route("api/activity-log")]
[Authorize]
public class ActivityLogController : ControllerBase
{
    private readonly ITenantActivityReadService _activityReadService;
    private readonly ActivityLogCsvBuilder _csvBuilder;
    private readonly ITenantContext _tenantContext;

    public ActivityLogController(ITenantActivityReadService activityReadService, ActivityLogCsvBuilder csvBuilder, ITenantContext tenantContext)
    {
        _activityReadService = activityReadService;
        _csvBuilder = csvBuilder;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    [RequirePermission("User.Manage")]
    public async Task<ActionResult<IReadOnlyList<TenantActivityLogEntryDto>>> GetRecent(
        int take, int skip, DateOnly? from, DateOnly? to, string? action, Guid? actorUserId, CancellationToken cancellationToken)
        => Ok(await _activityReadService.GetRecent(
            _tenantContext.TenantId, take == 0 ? 10 : take, skip, from, to, action, actorUserId, cancellationToken));

    [HttpGet("count")]
    [RequirePermission("User.Manage")]
    public async Task<ActionResult<int>> GetCount(
        DateOnly? from, DateOnly? to, string? action, Guid? actorUserId, CancellationToken cancellationToken)
        => Ok(await _activityReadService.GetCount(
            _tenantContext.TenantId, from, to, action, actorUserId, cancellationToken));

    // Powers the action-type filter dropdown — see ITenantActivityReadService.GetDistinctActions.
    [HttpGet("actions")]
    [RequirePermission("User.Manage")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetDistinctActions(CancellationToken cancellationToken)
        => Ok(await _activityReadService.GetDistinctActions(_tenantContext.TenantId, cancellationToken));

    [HttpGet("export.csv")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> Export(DateOnly? from, DateOnly? to, string? action, Guid? actorUserId, CancellationToken cancellationToken)
    {
        var file = await _csvBuilder.Build(_tenantContext.TenantId, from, to, action, actorUserId, cancellationToken);
        return File(file, "text/csv", "Activity-Log.csv");
    }
}
