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
}

public record InviteUserRequest(string Email, string FirstName, string LastName, string Password, string Role);
