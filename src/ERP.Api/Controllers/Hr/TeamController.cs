using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Employees.GetEmployeeUserId;
using ERP.Modules.HR.Application.Leave.GetLeaveRequest;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Application.Performance.Goals;
using ERP.Modules.HR.Application.Performance.Reviews;
using ERP.Modules.HR.Application.Performance.Reviews.GetReview;
using ERP.Modules.HR.Application.Team.ApproveTeamLeave;
using ERP.Modules.HR.Application.Team.GetMyDirectReports;
using ERP.Modules.HR.Application.Team.GetTeamAttendance;
using ERP.Modules.HR.Application.Team.GetTeamAllLeave;
using ERP.Modules.HR.Application.Team.GetTeamPendingLeave;
using ERP.Modules.HR.Application.Team.RejectTeamLeave;
using ERP.Modules.Payroll.Application.SalaryRevisions;
using ERP.Modules.Payroll.Application.SalaryRevisions.GetMySalaryRevisionRequests;
using ERP.Modules.Payroll.Application.SalaryRevisions.RequestSalaryRevision;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// The manager tier between Admin (org-wide) and Employee (self only) — see
// PlanCatalog.ManagerRolePermissionCodes. Team.View/Leave.ApproveTeam are scoped by
// construction: every handler here resolves "my direct reports" from
// Employee.ManagerId server-side, never from a caller-supplied employee/team id, so
// there's no parameter to tamper with to see or act on someone else's team.
[ApiController]
[Route("api/hr/team")]
[Authorize]
[RequireModule("HR")]
public class TeamController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly INotificationService _notificationService;

    public TeamController(IMediator mediator, ITenantContext tenantContext, INotificationService notificationService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _notificationService = notificationService;
    }

    [HttpGet("direct-reports")]
    [RequirePermission("Team.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetDirectReports(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyDirectReportsQuery(), cancellationToken));

    [HttpGet("direct-reports/{id:guid}")]
    [RequirePermission("Team.View")]
    public async Task<ActionResult<TeamMemberDetailDto>> GetDirectReportDetail(Guid id, CancellationToken cancellationToken)
    {
        var directReports = await _mediator.Send(new GetMyDirectReportsQuery(), cancellationToken);
        var employee = directReports.FirstOrDefault(r => r.Id == id);
        if (employee is null) return NotFound();

        var leaveTask = _mediator.Send(new GetLeaveRequestsForEmployeeQuery(id), cancellationToken);
        var attendanceTask = _mediator.Send(new GetAttendanceForEmployeeQuery(id), cancellationToken);
        await Task.WhenAll(leaveTask, attendanceTask);

        IReadOnlyList<GoalDto> goals = [];
        IReadOnlyList<ReviewDto> reviews = [];
        try { goals = (await _mediator.Send(new GetTeamGoalsQuery(), cancellationToken)).Where(g => g.EmployeeId == id).ToList(); } catch { }
        try { reviews = (await _mediator.Send(new GetTeamReviewsQuery(), cancellationToken)).Where(r => r.EmployeeId == id).ToList(); } catch { }

        return Ok(new TeamMemberDetailDto(
            employee,
            leaveTask.Result.OrderByDescending(l => l.RequestedAt).Take(10).ToList(),
            attendanceTask.Result.OrderByDescending(a => a.Date).Take(30).ToList(),
            goals,
            reviews));
    }

    [HttpGet("attendance")]
    [RequirePermission("Team.View")]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> GetAttendance(
        [FromQuery] DateOnly? date, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTeamAttendanceQuery(date ?? DateOnly.FromDateTime(DateTime.UtcNow)), cancellationToken));

    [HttpGet("leave")]
    [RequirePermission("Team.View")]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> GetAllTeamLeave(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTeamAllLeaveQuery(), cancellationToken));

    [HttpGet("leave/pending")]
    [RequirePermission("Leave.ApproveTeam")]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> GetPendingLeave(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTeamPendingLeaveQuery(), cancellationToken));

    [HttpPost("leave/{id:guid}/approve")]
    [RequirePermission("Leave.ApproveTeam")]
    public async Task<IActionResult> ApproveLeave(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ApproveTeamLeaveCommand(id), cancellationToken);
        await NotifyLeaveEmployee(id, "Leave request approved", "approved", cancellationToken);
        return NoContent();
    }

    [HttpPost("leave/{id:guid}/reject")]
    [RequirePermission("Leave.ApproveTeam")]
    public async Task<IActionResult> RejectLeave(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectTeamLeaveCommand(id), cancellationToken);
        await NotifyLeaveEmployee(id, "Leave request rejected", "rejected", cancellationToken);
        return NoContent();
    }

    private async Task NotifyLeaveEmployee(Guid leaveRequestId, string title, string verb, CancellationToken cancellationToken)
    {
        var leaveRequest = await _mediator.Send(new GetLeaveRequestQuery(leaveRequestId), cancellationToken);
        if (leaveRequest is null) return;

        var userId = await _mediator.Send(new GetEmployeeUserIdQuery(leaveRequest.EmployeeId), cancellationToken);
        if (userId is null) return;

        var body = $"Your {leaveRequest.LeaveType} leave request ({leaveRequest.StartDate:MMM d} – {leaveRequest.EndDate:MMM d}) was {verb}.";
        await _notificationService.Create(
            _tenantContext.TenantId, userId.Value, title, body, "/hr/leave", NotificationCategory.LeaveDecision, cancellationToken);
    }

    [HttpGet("goals")]
    [RequirePermission("Goal.ViewTeam")]
    public async Task<ActionResult<IReadOnlyList<GoalDto>>> GetTeamGoals(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTeamGoalsQuery(), cancellationToken));

    [HttpGet("reviews")]
    [RequirePermission("Review.ManageTeam")]
    public async Task<ActionResult<IReadOnlyList<ReviewDto>>> GetTeamReviews(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTeamReviewsQuery(), cancellationToken));

    [HttpPost("reviews")]
    [RequirePermission("Review.ManageTeam")]
    public async Task<ActionResult<Guid>> CreateReview(CreateReviewRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateReviewCommand(body.EmployeeId, body.PeriodStart, body.PeriodEnd), cancellationToken));

    [HttpPost("reviews/{id:guid}/submit")]
    [RequirePermission("Review.ManageTeam")]
    public async Task<IActionResult> SubmitReview(Guid id, SubmitReviewRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SubmitReviewCommand(id, body.OverallRating, body.ManagerComments), cancellationToken);
        await NotifyEmployeeReviewReady(id, cancellationToken);
        return NoContent();
    }

    // The employee doesn't otherwise know their review is ready to acknowledge
    // until they happen to check My Workspace — mirrors LeaveController.NotifyEmployee's
    // "no linked login, no notification" fallback.
    private async Task NotifyEmployeeReviewReady(Guid reviewId, CancellationToken cancellationToken)
    {
        var review = await _mediator.Send(new GetReviewQuery(reviewId), cancellationToken);
        if (review is null) return;

        var userId = await _mediator.Send(new GetEmployeeUserIdQuery(review.EmployeeId), cancellationToken);
        if (userId is null) return;

        var body = $"Your manager submitted your performance review for {review.PeriodStart:MMM d} – {review.PeriodEnd:MMM d}. Take a look and acknowledge it.";
        await _notificationService.Create(
            _tenantContext.TenantId, userId.Value, "Your performance review is ready", body, "/my-workspace",
            NotificationCategory.ReviewReady, cancellationToken);
    }

    // Salary revision data belongs to the Payroll module — same [RequireModule]
    // layering as payslips/loans on EssController. Ownership (the target employee
    // must be one of my direct reports) is checked inside
    // RequestSalaryRevisionCommandHandler itself, the same shape as CreateReview.
    [HttpPost("salary-revisions")]
    [RequirePermission("SalaryRevision.RequestTeam")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<Guid>> RequestSalaryRevision(RequestSalaryRevisionRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new RequestSalaryRevisionCommand(body.EmployeeId, body.ProposedBasic, body.ProposedHra, body.ProposedSpecialAllowance, body.EffectiveFrom, body.Reason),
            cancellationToken));

    [HttpGet("salary-revisions")]
    [RequirePermission("SalaryRevision.RequestTeam")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<IReadOnlyList<SalaryRevisionRequestDto>>> GetMySalaryRevisions(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMySalaryRevisionRequestsQuery(), cancellationToken));
}

public record TeamMemberDetailDto(
    EmployeeDto Profile,
    IReadOnlyList<LeaveRequestDto> RecentLeave,
    IReadOnlyList<AttendanceRecordDto> RecentAttendance,
    IReadOnlyList<GoalDto> Goals,
    IReadOnlyList<ReviewDto> Reviews);

public record CreateReviewRequest(Guid EmployeeId, DateOnly PeriodStart, DateOnly PeriodEnd);

public record SubmitReviewRequest(int OverallRating, string ManagerComments);

public record RequestSalaryRevisionRequest(
    Guid EmployeeId, decimal ProposedBasic, decimal ProposedHra, decimal ProposedSpecialAllowance, DateOnly EffectiveFrom, string Reason);
