using ERP.BuildingBlocks.Identity;
using ERP.Platform.Authorization;
using ERP.Platform.Staff;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Admin;

// Platform staff provisioning (§10.2) — any authenticated staff member can list and
// invite another, mirroring how any org Admin can invite a teammate via
// UsersController (there's no granular staff-role system yet, RequirePlatformStaff
// is still a flat "staff or not" gate, same as everywhere else that checks it). This
// replaces /api/dev/platform-staff as the real, non-dev-only way a second staff
// account gets created — the dev endpoint remains for local bootstrap only (there's
// a chicken-and-egg problem: the very first staff account has to come from
// somewhere that isn't "an existing staff member invites you").
[ApiController]
[Route("api/admin/staff")]
[Authorize(AuthenticationSchemes = "AdminAuth")]
[RequirePlatformStaff]
public class StaffController : ControllerBase
{
    private readonly IPlatformStaffUserService _staffUserService;
    private readonly ICurrentUserContext _currentUserContext;

    public StaffController(IPlatformStaffUserService staffUserService, ICurrentUserContext currentUserContext)
    {
        _staffUserService = staffUserService;
        _currentUserContext = currentUserContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PlatformStaffUserSummary>>> List(CancellationToken cancellationToken)
        => Ok(await _staffUserService.GetAll(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<Guid>> Invite(InviteStaffRequest request, CancellationToken cancellationToken)
    {
        var staffUserId = await _staffUserService.Create(
            request.Email, request.FirstName, request.LastName, request.Password, cancellationToken);

        return Ok(staffUserId);
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(StaffChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var changed = await _staffUserService.ChangePassword(
            _currentUserContext.UserId, request.CurrentPassword, request.NewPassword, cancellationToken);

        return changed ? NoContent() : Unauthorized(new { error = "Incorrect current password." });
    }
}

public record InviteStaffRequest(string Email, string FirstName, string LastName, string Password);
public record StaffChangePasswordRequest(string CurrentPassword, string NewPassword);
