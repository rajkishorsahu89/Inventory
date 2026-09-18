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
    private readonly ITenantContext _tenantContext;

    public ActivityLogController(ITenantActivityReadService activityReadService, ITenantContext tenantContext)
    {
        _activityReadService = activityReadService;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    [RequirePermission("User.Manage")]
    public async Task<ActionResult<IReadOnlyList<TenantActivityLogEntryDto>>> GetRecent(int take, CancellationToken cancellationToken)
        => Ok(await _activityReadService.GetRecent(_tenantContext.TenantId, take == 0 ? 100 : take, cancellationToken));
}
