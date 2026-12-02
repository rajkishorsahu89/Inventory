using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Audit;
using ERP.Platform.Authorization;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ERP.Platform.Entitlement;

namespace ERP.Api.Controllers;

// Team management for the logged-in org: list users and invite new ones with a
// role (Admin or Employee). [RequirePermission("User.Manage")] — granted to Admin
// only, not Employee, so an invited teammate can't invite further teammates.
[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IModuleAccessService _moduleAccess;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITenantActivityLogger _activityLogger;

    public UsersController(
        IUserService userService, IModuleAccessService moduleAccess,
        ITenantContext tenantContext, ICurrentUserContext currentUserContext, ITenantActivityLogger activityLogger)
    {
        _userService = userService;
        _moduleAccess = moduleAccess;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _activityLogger = activityLogger;
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var user = await _userService.GetById(_currentUserContext.UserId, cancellationToken);
        if (user is null) return NotFound();
        return Ok(new { email = user.Email, firstName = user.FirstName, lastName = user.LastName });
    }

    [HttpGet]
    [RequirePermission("User.Manage")]
    public async Task<ActionResult<IReadOnlyList<UserSummary>>> List(CancellationToken cancellationToken)
        => Ok(await _userService.GetForOrganisation(_tenantContext.TenantId, cancellationToken));

    [HttpPost]
    [RequirePermission("User.Manage")]
    public async Task<ActionResult<Guid>> Invite(InviteUserRequest request, CancellationToken cancellationToken)
    {
        var userId = await _userService.Invite(
            _tenantContext.TenantId, request.Email, request.FirstName, request.LastName, request.Password, request.Role, cancellationToken);

        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "user.invited", $"Invited {request.Email} as {request.Role}.", cancellationToken);

        return Ok(userId);
    }

    // Admin-assisted reset for a teammate who forgot their password — there's no
    // self-service "forgot password" email flow (no email infrastructure in this
    // repo, see UserService.Invite's comment on the same constraint), so an org
    // Admin setting it directly is the honest alternative. ResetPassword re-checks
    // the target user belongs to this org (not just any org) and throws
    // DomainException otherwise — ExceptionMiddleware turns that into a clean 400
    // rather than a cross-org lookup ever succeeding.
    [HttpGet("{id:guid}/module-access")]
    [RequirePermission("User.Manage")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetModuleAccess(Guid id, CancellationToken cancellationToken)
        => Ok(await _moduleAccess.GetUserModuleAccess(_tenantContext.TenantId, id, cancellationToken));

    [HttpPut("{id:guid}/module-access")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> SetModuleAccess(Guid id, SetModuleAccessRequest request, CancellationToken cancellationToken)
    {
        await _moduleAccess.SetUserModuleAccess(_tenantContext.TenantId, id, request.ModuleCodes, cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "user.module_access_changed",
            $"Updated module access for user {id}: {string.Join(", ", request.ModuleCodes)}.", cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/role")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> ChangeRole(Guid id, ChangeRoleRequest request, CancellationToken cancellationToken)
    {
        await _userService.ChangeRole(_tenantContext.TenantId, id, request.Role, cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "user.role_changed", $"Changed role for user {id} to {request.Role}.", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reset-password")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> ResetPassword(Guid id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await _userService.ResetPassword(_tenantContext.TenantId, id, request.NewPassword, cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "user.password_reset", $"Reset the password for user {id}.", cancellationToken);
        return NoContent();
    }

    // Manual suspension — distinct from what happens automatically when HR offboards
    // an employee who has ESS access linked (see EmployeeOffboardedEventHandler):
    // this is the direct path, for any user, not just ones with an Employee record.
    // Same "can't deactivate yourself" guard as the Admin Portal's StaffController.
    [HttpPost("{id:guid}/deactivate")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        if (id == _currentUserContext.UserId)
            return BadRequest(new { error = "You cannot deactivate your own account." });

        await _userService.Deactivate(_tenantContext.TenantId, id, cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "user.deactivated", $"Deactivated user {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reactivate")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken)
    {
        await _userService.Reactivate(_tenantContext.TenantId, id, cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "user.reactivated", $"Reactivated user {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/branch-scope")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> SetBranchScope(Guid id, SetBranchScopeRequest request, CancellationToken cancellationToken)
    {
        await _userService.SetBranchScope(_tenantContext.TenantId, id, request.BranchIds, cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "user.branch_scope_changed",
            $"Set branch scope for user {id}: {(request.BranchIds?.Any() == true ? string.Join(", ", request.BranchIds) : "unrestricted")}.",
            cancellationToken);
        return NoContent();
    }
}

public record InviteUserRequest(string Email, string FirstName, string LastName, string Password, string Role);
public record ResetPasswordRequest(string NewPassword);
public record ChangeRoleRequest(string Role);
public record SetModuleAccessRequest(IReadOnlyList<string> ModuleCodes);
public record SetBranchScopeRequest(IReadOnlyList<Guid>? BranchIds);
