using ERP.BuildingBlocks.Identity;
using ERP.Platform.Authorization;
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
[AllowWithoutMfa]
[AllowWithoutPasswordChange]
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
        if (user is null) return NotFound();

        var requiredByOrganisation = !user.MfaEnabled && await _userService.RequiresMfaSetup(user.Id, cancellationToken);
        return Ok(new MfaStatusResponse(user.MfaEnabled, requiredByOrganisation));
    }

    [HttpPost("enroll")]
    public async Task<ActionResult<MfaEnrollResponse>> Enroll(CancellationToken cancellationToken)
    {
        var (secret, otpAuthUri) = await _userService.EnrollMfa(_currentUserContext.UserId, cancellationToken);
        return Ok(new MfaEnrollResponse(secret, otpAuthUri));
    }

    [HttpPost("confirm")]
    public async Task<ActionResult<MfaBackupCodesResponse>> Confirm(MfaConfirmRequest request, CancellationToken cancellationToken)
    {
        var codes = await _userService.ConfirmMfa(_currentUserContext.UserId, request.Code, cancellationToken);
        return codes is null ? BadRequest(new { error = "Invalid code." }) : Ok(new MfaBackupCodesResponse(codes));
    }

    [HttpPost("disable")]
    public async Task<IActionResult> Disable(MfaPasswordRequest request, CancellationToken cancellationToken)
    {
        var disabled = await _userService.DisableMfa(_currentUserContext.UserId, request.Password, cancellationToken);
        return disabled ? NoContent() : Unauthorized(new { error = "Incorrect password." });
    }

    // Not part of initial enrollment (that already returns a set via Confirm) — for
    // "I used them all" or "I think mine leaked". Invalidates any still-unused codes.
    [HttpPost("backup-codes/regenerate")]
    public async Task<ActionResult<MfaBackupCodesResponse>> RegenerateBackupCodes(MfaPasswordRequest request, CancellationToken cancellationToken)
    {
        var codes = await _userService.RegenerateBackupCodes(_currentUserContext.UserId, request.Password, cancellationToken);
        return Ok(new MfaBackupCodesResponse(codes));
    }
}

public record MfaStatusResponse(bool Enabled, bool RequiredByOrganisation);
public record MfaEnrollResponse(string Secret, string OtpAuthUri);
public record MfaConfirmRequest(string Code);
public record MfaPasswordRequest(string Password);
public record MfaBackupCodesResponse(IReadOnlyList<string> BackupCodes);
