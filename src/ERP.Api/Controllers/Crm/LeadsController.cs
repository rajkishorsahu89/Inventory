using ERP.Modules.Crm.Application.Activities.GetActivitiesForLead;
using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using ERP.Modules.Crm.Application.Activities.LogActivityForLead;
using ERP.Modules.Crm.Application.Leads.ConvertLead;
using ERP.Modules.Crm.Application.Leads.CreateLead;
using ERP.Modules.Crm.Application.Leads.DisqualifyLead;
using ERP.Modules.Crm.Application.Leads.GetLead;
using ERP.Modules.Crm.Application.Leads.GetLeads;
using ERP.Modules.Crm.Application.Leads.QualifyLead;
using ERP.Modules.Crm.Application.Leads.UpdateLead;
using ERP.Modules.Crm.Domain.Activities;
using ERP.Modules.Crm.Domain.Leads;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Audit;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/leads")]
[Authorize]
[RequireModule("CRM")]
public class LeadsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITenantActivityLogger _activityLogger;

    public LeadsController(
        IMediator mediator, ITenantContext tenantContext, ICurrentUserContext currentUserContext, ITenantActivityLogger activityLogger)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _activityLogger = activityLogger;
    }

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<LeadDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLeadsQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<LeadDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var lead = await _mediator.Send(new GetLeadQuery(id), cancellationToken);
        return lead is null ? NotFound() : Ok(lead);
    }

    [HttpGet("{id:guid}/activities")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<ActivityDto>>> GetActivities(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetActivitiesForLeadQuery(id), cancellationToken));

    [HttpPost("{id:guid}/activities")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<Guid>> LogActivity(Guid id, LogLeadActivityRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new LogActivityForLeadCommand(id, body.Type, body.Notes, body.OccurredAt), cancellationToken));

    [HttpPost]
    [RequirePermission("Lead.Create")]
    public async Task<ActionResult<Guid>> Create(CreateLeadCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateLeadRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(
            new UpdateLeadCommand(id, body.FirstName, body.LastName, body.Company, body.Email, body.Phone, body.Source),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/qualify")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Qualify(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new QualifyLeadCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "lead.qualified", $"Qualified lead {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/disqualify")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Disqualify(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DisqualifyLeadCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "lead.disqualified", $"Disqualified lead {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/convert")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<ConvertLeadResult>> Convert(Guid id, ConvertLeadRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new ConvertLeadCommand(id, request.OpportunityTitle, request.EstimatedValue, request.ExpectedCloseDate), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "lead.converted",
            $"Converted lead {id} into contact {result.ContactId} and opportunity {result.OpportunityId}.", cancellationToken);
        return Ok(result);
    }
}

public record ConvertLeadRequest(string OpportunityTitle, decimal EstimatedValue, DateOnly? ExpectedCloseDate);

public record UpdateLeadRequest(string FirstName, string LastName, string Company, string Email, string? Phone, LeadSource Source);

public record LogLeadActivityRequest(ActivityType Type, string Notes, DateTime OccurredAt);
