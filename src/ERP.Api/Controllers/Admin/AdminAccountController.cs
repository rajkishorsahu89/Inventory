using ERP.BuildingBlocks.Identity;
using ERP.Platform.Authorization;
using ERP.Platform.Sessions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Admin;

// Self-service session management for platform staff — same shape as
// AccountController's /api/me/sessions for customer-org users, gated purely by
// [Authorize] + the caller's own identity (any authenticated staff member can see
// and revoke their own sessions, not just SuperAdmin).
[ApiController]
[Route("api/admin/me")]
[Authorize(AuthenticationSchemes = "AdminAuth")]
[RequirePlatformStaff]
public class AdminAccountController : ControllerBase
{
    private readonly IPlatformStaffSessionService _sessionService;
    private readonly ICurrentUserContext _currentUserContext;

    public AdminAccountController(IPlatformStaffSessionService sessionService, ICurrentUserContext currentUserContext)
    {
        _sessionService = sessionService;
        _currentUserContext = currentUserContext;
    }

    [HttpGet("sessions")]
    public async Task<ActionResult<IReadOnlyList<PlatformStaffSessionDto>>> GetSessions(CancellationToken cancellationToken)
    {
        var sessions = await _sessionService.GetActiveForStaff(_currentUserContext.UserId, CurrentSessionId, cancellationToken);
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
