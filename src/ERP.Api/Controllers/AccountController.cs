using ERP.BuildingBlocks.Identity;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Self-service account actions gated purely by [Authorize] + the caller's own
// identity (ICurrentUserContext) — same reasoning as MeController's MFA endpoints:
// changing your own password isn't an org-administration action any permission
// model should gate. There's no "forgot password" email flow here (no email
// infrastructure in this repo, see UserService.Invite's comment) — UsersController's
// ResetPassword is the admin-assisted alternative for that case.
[ApiController]
[Route("api/me")]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ICurrentUserContext _currentUserContext;

    public AccountController(IUserService userService, ICurrentUserContext currentUserContext)
    {
        _userService = userService;
        _currentUserContext = currentUserContext;
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var changed = await _userService.ChangePassword(_currentUserContext.UserId, request.CurrentPassword, request.NewPassword, cancellationToken);
        return changed ? NoContent() : Unauthorized(new { error = "Incorrect current password." });
    }
}

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
