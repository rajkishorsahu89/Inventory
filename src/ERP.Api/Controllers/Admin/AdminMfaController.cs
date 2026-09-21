using ERP.BuildingBlocks.Identity;
using ERP.Platform.Authorization;
using ERP.Platform.Staff;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Admin;

// Local TOTP MFA self-service for platform staff, mirroring MeController's
// customer-org version — see that type's comment for the overall design. Staff
// MFA is pure opt-in with no org-wide-style enforcement toggle (there's no staff
// equivalent of Organisation.RequireMfaForAllUsers), so unlike MeController this
// has no "RequiredByOrganisation" flag.
[ApiController]
[Route("api/admin/me/mfa")]
[Authorize(AuthenticationSchemes = "AdminAuth")]
[RequirePlatformStaff]
public class AdminMfaController : ControllerBase
{
    private readonly IPlatformStaffUserService _staffUserService;
    private readonly ICurrentUserContext _currentUserContext;

    public AdminMfaController(IPlatformStaffUserService staffUserService, ICurrentUserContext currentUserContext)
    {
        _staffUserService = staffUserService;
        _currentUserContext = currentUserContext;
    }

    [HttpGet]
    public async Task<ActionResult<AdminMfaStatusResponse>> GetStatus(CancellationToken cancellationToken)
    {
        var user = await _staffUserService.GetById(_currentUserContext.UserId, cancellationToken);
        if (user is null) return NotFound();

        return Ok(new AdminMfaStatusResponse(user.MfaEnabled));
    }

    [HttpPost("enroll")]
    public async Task<ActionResult<AdminMfaEnrollResponse>> Enroll(CancellationToken cancellationToken)
    {
        var (secret, otpAuthUri) = await _staffUserService.EnrollMfa(_currentUserContext.UserId, cancellationToken);
        return Ok(new AdminMfaEnrollResponse(secret, otpAuthUri));
    }

    [HttpPost("confirm")]
    public async Task<ActionResult<AdminMfaBackupCodesResponse>> Confirm(AdminMfaConfirmRequest request, CancellationToken cancellationToken)
    {
        var codes = await _staffUserService.ConfirmMfa(_currentUserContext.UserId, request.Code, cancellationToken);
        return codes is null ? BadRequest(new { error = "Invalid code." }) : Ok(new AdminMfaBackupCodesResponse(codes));
    }

    [HttpPost("disable")]
    public async Task<IActionResult> Disable(AdminMfaPasswordRequest request, CancellationToken cancellationToken)
    {
        var disabled = await _staffUserService.DisableMfa(_currentUserContext.UserId, request.Password, cancellationToken);
        return disabled ? NoContent() : Unauthorized(new { error = "Incorrect password." });
    }

    [HttpPost("backup-codes/regenerate")]
    public async Task<ActionResult<AdminMfaBackupCodesResponse>> RegenerateBackupCodes(AdminMfaPasswordRequest request, CancellationToken cancellationToken)
    {
        var codes = await _staffUserService.RegenerateBackupCodes(_currentUserContext.UserId, request.Password, cancellationToken);
        return Ok(new AdminMfaBackupCodesResponse(codes));
    }
}

public record AdminMfaStatusResponse(bool Enabled);
public record AdminMfaEnrollResponse(string Secret, string OtpAuthUri);
public record AdminMfaConfirmRequest(string Code);
public record AdminMfaPasswordRequest(string Password);
public record AdminMfaBackupCodesResponse(IReadOnlyList<string> BackupCodes);
