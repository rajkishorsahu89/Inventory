using ERP.Modules.HR.Application.Performance.Reviews;
using ERP.Modules.HR.Application.Performance.Reviews.GetAllReviews;
using ERP.Modules.HR.Application.Performance.Reviews.LaunchReviewCycle;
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
}

public record LaunchReviewCycleRequest(DateOnly PeriodStart, DateOnly PeriodEnd);
