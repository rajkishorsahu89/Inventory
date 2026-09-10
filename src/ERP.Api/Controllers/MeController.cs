using ERP.BuildingBlocks.Identity;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Local TOTP MFA self-service (§6.6, external Entra federation deferred) — gated
// only by [Authorize] + the caller's own identity (ICurrentUserContext), not a
// RequirePermission code: managing your own second factor isn't an
// org-administration action any role/permission model should gate, it's just
// "prove you're still you." First endpoint in the API gated purely this way — see
// EssController for the closest existing precedent, which still layers
// RequirePermission on top because ESS actions are HR-domain actions, not account
// security.
[ApiController]
[Route("api/me/mfa")]
[Authorize]
public class MeController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ICurrentUserContext _currentUserContext;

    public MeController(IUserService userService, ICurrentUserContext currentUserContext)
    {
        _userService = userService;
        _currentUserContext = currentUserContext;
    }

    [HttpGet]
    public async Task<ActionResult<MfaStatusResponse>> GetStatus(CancellationToken cancellationToken)
    {
        var user = await _userService.GetById(_currentUserContext.UserId, cancellationToken);
        return user is null ? NotFound() : Ok(new MfaStatusResponse(user.MfaEnabled));
    }

    [HttpPost("enroll")]
    public async Task<ActionResult<MfaEnrollResponse>> Enroll(CancellationToken cancellationToken)
    {
        var (secret, otpAuthUri) = await _userService.EnrollMfa(_currentUserContext.UserId, cancellationToken);
        return Ok(new MfaEnrollResponse(secret, otpAuthUri));
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> Confirm(MfaConfirmRequest request, CancellationToken cancellationToken)
    {
        var confirmed = await _userService.ConfirmMfa(_currentUserContext.UserId, request.Code, cancellationToken);
        return confirmed ? NoContent() : BadRequest(new { error = "Invalid code." });
    }

    [HttpPost("disable")]
    public async Task<IActionResult> Disable(MfaDisableRequest request, CancellationToken cancellationToken)
    {
        var disabled = await _userService.DisableMfa(_currentUserContext.UserId, request.Password, cancellationToken);
        return disabled ? NoContent() : Unauthorized(new { error = "Incorrect password." });
    }
}

public record MfaStatusResponse(bool Enabled);
public record MfaEnrollResponse(string Secret, string OtpAuthUri);
public record MfaConfirmRequest(string Code);
public record MfaDisableRequest(string Password);
