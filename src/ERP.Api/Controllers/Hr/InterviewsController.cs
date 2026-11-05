using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees.GetEmployeeUserId;
using ERP.Modules.HR.Application.Recruitment.Interviews;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Flat, same shape as ApplicationsController — schedule/feedback only ever need
// the interview's own id (or the application id for scheduling/listing), never a
// posting id.
[ApiController]
[Route("api/hr/interviews")]
[Authorize]
[RequireModule("HR")]
public class InterviewsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly INotificationService _notificationService;

    public InterviewsController(IMediator mediator, ITenantContext tenantContext, INotificationService notificationService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _notificationService = notificationService;
    }

    [HttpPost]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<Guid>> Schedule(ScheduleInterviewRequest body, CancellationToken cancellationToken)
    {
        var id = await _mediator.Send(
            new ScheduleInterviewCommand(body.JobApplicationId, body.InterviewerEmployeeId, body.ScheduledAt, body.RoundLabel, body.Notes), cancellationToken);

        // Best-effort: the interviewer only sees this if their Employee record is
        // linked to a login (see LeaveController.NotifyEmployee for the same
        // not-every-employee-has-a-login caveat).
        var interviewerUserId = await _mediator.Send(new GetEmployeeUserIdQuery(body.InterviewerEmployeeId), cancellationToken);
        if (interviewerUserId is not null)
        {
            var notificationBody = $"You've been scheduled to interview a candidate on {body.ScheduledAt:MMM d, yyyy h:mm tt}.";
            await _notificationService.Create(
                _tenantContext.TenantId, interviewerUserId.Value, "New interview scheduled", notificationBody, "/hr/recruitment",
                NotificationCategory.Recruitment, cancellationToken);
        }

        return Ok(id);
    }

    [HttpPost("{id:guid}/feedback")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> SubmitFeedback(Guid id, SubmitFeedbackRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SubmitInterviewFeedbackCommand(id, body.Rating, body.Feedback, body.TechnicalRating, body.CommunicationRating, body.ProblemSolvingRating, body.CultureFitRating), cancellationToken);
        return NoContent();
    }

    [HttpGet("application/{jobApplicationId:guid}")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<IReadOnlyList<InterviewDto>>> GetForApplication(Guid jobApplicationId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetInterviewsForApplicationQuery(jobApplicationId), cancellationToken));
}

public record ScheduleInterviewRequest(Guid JobApplicationId, Guid InterviewerEmployeeId, DateTimeOffset ScheduledAt, string? RoundLabel, string? Notes);

public record SubmitFeedbackRequest(int Rating, string Feedback, int? TechnicalRating, int? CommunicationRating, int? ProblemSolvingRating, int? CultureFitRating);
