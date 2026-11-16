using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using ERP.Modules.Crm.Application.Activities.LogActivity;
using ERP.Modules.Crm.Application.Activities.UpdateNote;
using ERP.Modules.Crm.Application.Opportunities.AdvanceOpportunityStage;
using ERP.Modules.Crm.Application.Opportunities.CreateOpportunity;
using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using ERP.Modules.Crm.Application.Opportunities.GetOpportunity;
using ERP.Modules.Crm.Application.Opportunities.GetPipelineByStage;
using ERP.Modules.Crm.Application.Opportunities.MarkOpportunityLost;
using ERP.Modules.Crm.Application.Opportunities.MarkOpportunityWon;
using ERP.Modules.Crm.Application.Opportunities.ReassignOpportunity;
using ERP.Modules.Crm.Application.Opportunities.UpdateOpportunity;
using ERP.Modules.Crm.Domain.Activities;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Audit;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/opportunities")]
[Authorize]
[RequireModule("CRM")]
public class OpportunitiesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITenantActivityLogger _activityLogger;

    public OpportunitiesController(
        IMediator mediator, ITenantContext tenantContext, ICurrentUserContext currentUserContext, ITenantActivityLogger activityLogger)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _activityLogger = activityLogger;
    }

    [HttpGet]
    [RequirePermission("Opportunity.View")]
    public async Task<ActionResult<IReadOnlyList<OpportunityDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetOpportunitiesQuery(), cancellationToken));

    [HttpGet("pipeline-by-stage")]
    [RequirePermission("Opportunity.View")]
    public async Task<ActionResult<IReadOnlyList<PipelineStageSummaryDto>>> GetPipelineByStage(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPipelineByStageQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Opportunity.View")]
    public async Task<ActionResult<OpportunityDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var opportunity = await _mediator.Send(new GetOpportunityQuery(id), cancellationToken);
        return opportunity is null ? NotFound() : Ok(opportunity);
    }

    [HttpGet("{id:guid}/activities")]
    [RequirePermission("Opportunity.View")]
    public async Task<ActionResult<IReadOnlyList<ActivityDto>>> GetActivities(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetActivitiesForOpportunityQuery(id), cancellationToken));

    [HttpPost("{id:guid}/activities")]
    [RequirePermission("Opportunity.Manage")]
    public async Task<ActionResult<Guid>> LogActivity(Guid id, LogActivityRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new LogActivityCommand(id, body.Type, body.Notes, body.OccurredAt, _currentUserContext.UserId), cancellationToken));

    [HttpPatch("{id:guid}/activities/{activityId:guid}")]
    [RequirePermission("Opportunity.Manage")]
    public async Task<IActionResult> UpdateNote(Guid id, Guid activityId, UpdateOpportunityNoteRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateNoteCommand(activityId, body.Notes, _currentUserContext.UserId), cancellationToken);
        return NoContent();
    }

    [HttpPost]
    [RequirePermission("Opportunity.Create")]
    public async Task<ActionResult<Guid>> Create(CreateOpportunityCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Opportunity.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateOpportunityRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateOpportunityCommand(id, body.Title, body.EstimatedValue, body.ExpectedCloseDate), cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/owner")]
    [RequirePermission("Opportunity.Manage")]
    public async Task<IActionResult> Reassign(Guid id, ReassignOpportunityRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReassignOpportunityCommand(id, body.NewOwnerId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/advance-stage")]
    [RequirePermission("Opportunity.Manage")]
    public async Task<IActionResult> AdvanceStage(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AdvanceOpportunityStageCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/mark-won")]
    [RequirePermission("Opportunity.Manage")]
    public async Task<IActionResult> MarkWon(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new MarkOpportunityWonCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "opportunity.won", $"Marked opportunity {id} as won.", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/mark-lost")]
    [RequirePermission("Opportunity.Manage")]
    public async Task<IActionResult> MarkLost(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new MarkOpportunityLostCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "opportunity.lost", $"Marked opportunity {id} as lost.", cancellationToken);
        return NoContent();
    }
}

public record UpdateOpportunityRequest(string Title, decimal EstimatedValue, DateOnly? ExpectedCloseDate);
public record ReassignOpportunityRequest(Guid? NewOwnerId);
public record LogActivityRequest(ActivityType Type, string Notes, DateTime OccurredAt);
public record UpdateOpportunityNoteRequest(string Notes);
