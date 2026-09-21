using ERP.BuildingBlocks.Identity;
using ERP.Platform.Authorization;
using ERP.Platform.Staff;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Admin;

// Platform staff provisioning (§10.2). Listing is open to any authenticated staff
// member (RequirePlatformStaff), but inviting another staff member is
// [RequireSuperAdmin] — see ERP.Platform.Staff.StaffRole for why this is a fixed
// two-tier split rather than a granular permission system. This is the real,
// non-dev-only way a second staff account gets created — the dev-only
// /api/dev/platform-staff endpoint remains for local bootstrap (there's a genuine
// chicken-and-egg problem: the very first staff account can't come from "an
// existing staff member invites you").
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
    [RequireSuperAdmin]
    public async Task<ActionResult<Guid>> Invite(InviteStaffRequest request, CancellationToken cancellationToken)
    {
        var staffUserId = await _staffUserService.Create(
            request.Email, request.FirstName, request.LastName, request.Password, request.Role, cancellationToken);

        return Ok(staffUserId);
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(StaffChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var changed = await _staffUserService.ChangePassword(
            _currentUserContext.UserId, request.CurrentPassword, request.NewPassword, cancellationToken);

        return changed ? NoContent() : Unauthorized(new { error = "Incorrect current password." });
    }

    // Self-deactivation is blocked here, not in the domain/service layer — "can I
    // act on myself" depends on who's calling, which only the controller knows.
    // Without this, a SuperAdmin locking out their own account would need a direct
    // DB edit to get back in (the two-tier role split has no "super-SuperAdmin").
    [HttpPost("{id:guid}/deactivate")]
    [RequireSuperAdmin]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        if (id == _currentUserContext.UserId)
            return BadRequest(new { error = "You cannot deactivate your own account." });

        await _staffUserService.Deactivate(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reactivate")]
    [RequireSuperAdmin]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken)
    {
        await _staffUserService.Reactivate(id, cancellationToken);
        return NoContent();
    }
}

public record InviteStaffRequest(string Email, string FirstName, string LastName, string Password, StaffRole Role);
public record StaffChangePasswordRequest(string CurrentPassword, string NewPassword);
