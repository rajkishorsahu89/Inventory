using ERP.Modules.HR.Application.Surveys;
using ERP.Modules.HR.Application.Surveys.CloseSurvey;
using ERP.Modules.HR.Application.Surveys.CreateSurvey;
using ERP.Modules.HR.Application.Surveys.GetSurveyResults;
using ERP.Modules.HR.Application.Surveys.GetSurveys;
using ERP.Modules.HR.Application.Surveys.PublishSurvey;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Admin management of eNPS-style pulse surveys — gated by its own Survey.View/
// Manage permissions, not granted to the Manager/Employee role shapes in
// PlanCatalog, the same "org-wide broadcast/config is Admin-only by default"
// reasoning AnnouncementsController already applies. Responding is a separate,
// ESS-only action (see EssController) that never touches this controller.
[ApiController]
[Route("api/hr/surveys")]
[Authorize]
[RequireModule("HR")]
public class SurveysController : ControllerBase
{
    private readonly IMediator _mediator;

    public SurveysController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Survey.View")]
    public async Task<ActionResult<IReadOnlyList<SurveyDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetSurveysQuery(), cancellationToken));

    [HttpGet("{id:guid}/results")]
    [RequirePermission("Survey.View")]
    public async Task<ActionResult<SurveyResultsDto>> GetResults(Guid id, CancellationToken cancellationToken)
    {
        var results = await _mediator.Send(new GetSurveyResultsQuery(id), cancellationToken);
        return results is null ? NotFound() : Ok(results);
    }

    [HttpPost]
    [RequirePermission("Survey.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateSurveyRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new CreateSurveyCommand(body.Title, body.Description, body.Question, body.DepartmentId, body.BranchId, body.ScheduledCloseDate, body.Questions),
            cancellationToken));

    [HttpPost("{id:guid}/publish")]
    [RequirePermission("Survey.Manage")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new PublishSurveyCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission("Survey.Manage")]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CloseSurveyCommand(id), cancellationToken);
        return NoContent();
    }
}

public record CreateSurveyRequest(
    string Title, string? Description, string? Question, Guid? DepartmentId, Guid? BranchId, DateOnly? ScheduledCloseDate,
    IReadOnlyList<string>? Questions = null);
