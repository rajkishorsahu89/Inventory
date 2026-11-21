using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Entitlement;
using ERP.Platform.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Every authenticated user's own notifications — no [RequirePermission], since
// unlike ActivityLogController (an org-admin-only view of everyone's activity)
// this is strictly self-scoped: an employee sees only their own notifications,
// same trust boundary as EssController's "always the caller's own employee record".
[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITenantContext _tenantContext;
    private readonly IEntitlementService _entitlementService;

    // Maps each module-scoped notification category to the permission-group prefix
    // that grants access to it. Categories absent from this map are personal
    // (leave decisions, announcements, etc.) and always shown.
    private static readonly IReadOnlyDictionary<NotificationCategory, string> CategoryPermissionGroup =
        new Dictionary<NotificationCategory, string>
        {
            [NotificationCategory.LowStock]                        = "Inventory",
            [NotificationCategory.StockTransferCompleted]          = "Inventory",
            [NotificationCategory.StockAdjustmentApprovalRequested]= "Inventory",
            [NotificationCategory.InspectionFailed]                = "Quality",
            [NotificationCategory.CorrectiveActionOverdue]         = "Quality",
            [NotificationCategory.WorkOrderCompleted]              = "Production",
            [NotificationCategory.AssetDueForDepreciation]         = "FixedAsset",
            [NotificationCategory.ContractApprovalRequested]       = "Contract",
            [NotificationCategory.PurchaseOrderApproved]           = "Purchasing",
            [NotificationCategory.RfqReceived]                     = "Purchasing",
            [NotificationCategory.NewSalesOrder]                   = "Sales",
            [NotificationCategory.QuotationAccepted]               = "Sales",
            [NotificationCategory.TicketAssigned]                  = "Sales",
            [NotificationCategory.WorkflowApprovalRequested]       = "Workflow",
            [NotificationCategory.WorkflowDecision]                = "Workflow",
        };

    public NotificationsController(
        INotificationService notificationService,
        ICurrentUserContext currentUserContext,
        ITenantContext tenantContext,
        IEntitlementService entitlementService)
    {
        _notificationService = notificationService;
        _currentUserContext = currentUserContext;
        _tenantContext = tenantContext;
        _entitlementService = entitlementService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetRecent(int take, CancellationToken cancellationToken)
    {
        var userPerms = await _entitlementService.GetUserPermissions(
            _currentUserContext.UserId, _tenantContext.TenantId, cancellationToken);
        var permGroups = userPerms
            .Select(PermissionCatalog.GroupOf)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var excluded = CategoryPermissionGroup
            .Where(kv => !permGroups.Contains(kv.Value))
            .Select(kv => kv.Key)
            .ToHashSet();

        return Ok(await _notificationService.GetRecent(
            _currentUserContext.UserId, take == 0 ? 30 : take, cancellationToken, excluded));
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
        => Ok(await _notificationService.GetUnreadCount(_currentUserContext.UserId, cancellationToken));

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await _notificationService.MarkRead(_currentUserContext.UserId, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        await _notificationService.MarkAllRead(_currentUserContext.UserId, cancellationToken);
        return NoContent();
    }

    [HttpGet("preferences")]
    public async Task<ActionResult<IReadOnlyList<NotificationPreferenceDto>>> GetPreferences(CancellationToken cancellationToken)
        => Ok(await _notificationService.GetPreferences(_currentUserContext.UserId, cancellationToken));

    [HttpPut("preferences/{category}")]
    public async Task<IActionResult> SetPreference(string category, SetNotificationPreferenceRequest body, CancellationToken cancellationToken)
    {
        var parsed = Enum.Parse<NotificationCategory>(category, ignoreCase: true);
        await _notificationService.SetPreference(_tenantContext.TenantId, _currentUserContext.UserId, parsed, body.Enabled, cancellationToken);
        return NoContent();
    }
}

public record SetNotificationPreferenceRequest(bool Enabled);
