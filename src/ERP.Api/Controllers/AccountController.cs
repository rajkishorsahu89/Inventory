using System.Security.Claims;
using ERP.BuildingBlocks.Identity;
using ERP.Platform.Authorization;
using ERP.Platform.Sessions;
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
[AllowWithoutMfa]
[AllowWithoutPasswordChange]
public class AccountController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IUserSessionService _sessionService;
    private readonly ICurrentUserContext _currentUserContext;

    public AccountController(IUserService userService, IUserSessionService sessionService, ICurrentUserContext currentUserContext)
    {
        _userService = userService;
        _sessionService = sessionService;
        _currentUserContext = currentUserContext;
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var changed = await _userService.ChangePassword(_currentUserContext.UserId, request.CurrentPassword, request.NewPassword, cancellationToken);
        return changed ? NoContent() : Unauthorized(new { error = "Incorrect current password." });
    }

    // Device/session self-service — same reasoning as MeController's MFA endpoints:
    // gated purely by [Authorize] + the caller's own identity, not a permission
    // code. CurrentSessionId comes straight off the request's own "sid" claim
    // (see Program.cs's OnTokenValidated) rather than ICurrentUserContext, which
    // only carries the user id.
    [HttpGet("profile")]
    public async Task<ActionResult<UserProfileDto>> GetProfile(CancellationToken cancellationToken)
    {
        var user = await _userService.GetById(_currentUserContext.UserId, cancellationToken);
        if (user is null) return NotFound();
        return Ok(new UserProfileDto(user.FirstName, user.LastName, user.Email));
    }

    [HttpGet("sessions")]
    public async Task<ActionResult<IReadOnlyList<UserSessionDto>>> GetSessions(CancellationToken cancellationToken)
    {
        var sessions = await _sessionService.GetActiveForUser(_currentUserContext.UserId, CurrentSessionId, cancellationToken);
        return Ok(sessions);
    }

    [HttpDelete("sessions/{id:guid}")]
    public async Task<IActionResult> RevokeSession(Guid id, CancellationToken cancellationToken)
    {
        await _sessionService.Revoke(_currentUserContext.UserId, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("sessions/revoke-others")]
    public async Task<IActionResult> RevokeOtherSessions(CancellationToken cancellationToken)
    {
        await _sessionService.RevokeAllOthers(_currentUserContext.UserId, CurrentSessionId, cancellationToken);
        return NoContent();
    }

    private Guid? CurrentSessionId =>
        Guid.TryParse(User.FindFirst("sid")?.Value, out var sid) ? sid : null;
}

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record UserProfileDto(string FirstName, string LastName, string Email);
