using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
    private readonly ITenantContext _tenantContext;

    public UsersController(IUserService userService, ITenantContext tenantContext)
    {
        _userService = userService;
        _tenantContext = tenantContext;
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

        return Ok(userId);
    }

    // Admin-assisted reset for a teammate who forgot their password — there's no
    // self-service "forgot password" email flow (no email infrastructure in this
    // repo, see UserService.Invite's comment on the same constraint), so an org
    // Admin setting it directly is the honest alternative. ResetPassword re-checks
    // the target user belongs to this org (not just any org) and throws
    // DomainException otherwise — ExceptionMiddleware turns that into a clean 400
    // rather than a cross-org lookup ever succeeding.
    [HttpPost("{id:guid}/reset-password")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> ResetPassword(Guid id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await _userService.ResetPassword(_tenantContext.TenantId, id, request.NewPassword, cancellationToken);
        return NoContent();
    }
}

public record InviteUserRequest(string Email, string FirstName, string LastName, string Password, string Role);
public record ResetPasswordRequest(string NewPassword);
