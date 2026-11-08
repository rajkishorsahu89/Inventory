using ERP.Modules.HR.Application.Performance.Reviews;
using ERP.Modules.HR.Application.Performance.Reviews.GetAllReviews;
using ERP.Modules.HR.Application.Performance.Reviews.LaunchReviewCycle;
using ERP.Modules.HR.Application.Performance.Reviews.PeerReview;
using ERP.Modules.HR.Application.Performance.Reviews.Templates;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// HR-admin scoped bulk action — distinct from TeamController's manager-scoped
// reviews endpoints, which create/submit one review at a time for a manager's own
// direct reports. This is the org-wide fan-out an HR admin uses to kick off a
// cycle (e.g. "H1 2026 reviews") for every active employee in one action, rather
// than relying on each manager to remember to create one per report.
[ApiController]
[Route("api/hr/review-cycles")]
[Authorize]
[RequireModule("HR")]
public class ReviewCyclesController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReviewCyclesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Review.ManageCycle")]
    public async Task<ActionResult<IReadOnlyList<ReviewDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllReviewsQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Review.ManageCycle")]
    public async Task<ActionResult<LaunchReviewCycleResult>> Launch(LaunchReviewCycleRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new LaunchReviewCycleCommand(body.PeriodStart, body.PeriodEnd), cancellationToken));

    // --- Peer / 360 reviews ---

    [HttpGet("{reviewId:guid}/peer-reviews")]
    [RequirePermission("Review.ManageCycle")]
    public async Task<ActionResult<IReadOnlyList<PeerReviewDto>>> GetPeerReviews(Guid reviewId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPeerReviewsQuery(reviewId), cancellationToken));

    [HttpPost("{reviewId:guid}/peer-reviews")]
    [RequirePermission("Review.ManageCycle")]
    public async Task<ActionResult<Guid>> NominateReviewer(Guid reviewId, NominateReviewerRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new NominateReviewerCommand(reviewId, body.PeerEmployeeId), cancellationToken));

    [HttpPost("peer-reviews/{peerReviewId:guid}/submit")]
    [RequirePermission("Review.Acknowledge")]
    public async Task<IActionResult> SubmitPeerReview(Guid peerReviewId, SubmitPeerReviewRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SubmitPeerReviewCommand(peerReviewId, body.Rating, body.Comments), cancellationToken);
        return NoContent();
    }

    // --- Review templates ---

    [HttpGet("templates")]
    [RequirePermission("Review.ManageCycle")]
    public async Task<ActionResult<IReadOnlyList<ReviewTemplateDto>>> GetTemplates(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetReviewTemplatesQuery(), cancellationToken));

    [HttpPost("templates")]
    [RequirePermission("Review.ManageCycle")]
    public async Task<ActionResult<Guid>> CreateTemplate(CreateReviewTemplateRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateReviewTemplateCommand(body.Name, body.Questions), cancellationToken));
}

public record LaunchReviewCycleRequest(DateOnly PeriodStart, DateOnly PeriodEnd);
public record NominateReviewerRequest(Guid PeerEmployeeId);
public record SubmitPeerReviewRequest(int Rating, string Comments);
public record CreateReviewTemplateRequest(string Name, IReadOnlyList<string> Questions);
