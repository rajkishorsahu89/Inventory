using ERP.Modules.Crm.Application.Activities.GetActivitiesForLead;
using ERP.Modules.Crm.Application.FollowUps.GetOverdueFollowUpCount;
using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using ERP.Modules.Crm.Application.Activities.LogActivityForLead;
using ERP.Modules.Crm.Application.Activities.UpdateNote;
using ERP.Modules.Crm.Application.Broadcast.GetBroadcastsForContact;
using ERP.Modules.Crm.Application.Broadcast.GetBroadcastsForLead;
using ERP.Modules.Crm.Application.Leads.ConvertLead;
using ERP.Modules.Crm.Application.Leads.CreateLead;
using ERP.Modules.Crm.Application.Leads.ImportLeads;
using ERP.Modules.Crm.Application.Leads.DisqualifyLead;
using ERP.Modules.Crm.Application.Leads.GetLead;
using ERP.Modules.Crm.Application.Leads.GetLeads;
using ERP.Modules.Crm.Application.Leads.MarkLeadContacted;
using ERP.Modules.Crm.Application.Leads.QualifyLead;
using ERP.Modules.Crm.Application.Leads.ReassignLead;
using ERP.Modules.Crm.Application.Leads.SetFollowUp;
using ERP.Modules.Crm.Application.Leads.UpdateLead;
using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using ERP.Modules.Crm.Application.Opportunities.GetOpportunitiesForLead;
using ERP.Modules.Crm.Domain.Activities;
using ERP.Modules.Crm.Domain.Leads;
using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Audit;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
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
    private readonly IEmailSender _emailSender;

    public LeadsController(
        IMediator mediator, ITenantContext tenantContext, ICurrentUserContext currentUserContext, ITenantActivityLogger activityLogger,
        IEmailSender emailSender)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _activityLogger = activityLogger;
        _emailSender = emailSender;
    }

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<LeadDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLeadsQuery(), cancellationToken));

    [HttpGet("overdue-follow-ups")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<int>> GetOverdueFollowUpCount(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetOverdueFollowUpCountQuery(), cancellationToken));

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
        => Ok(await _mediator.Send(new LogActivityForLeadCommand(id, body.Type, body.Notes, body.OccurredAt, AuthorId: _currentUserContext.UserId), cancellationToken));

    [HttpPatch("{id:guid}/activities/{activityId:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> UpdateNote(Guid id, Guid activityId, UpdateNoteRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateNoteCommand(activityId, body.Notes, _currentUserContext.UserId), cancellationToken);
        return NoContent();
    }

    // Actually sends an email (through the same org email infrastructure as
    // every other outbound message — see IEmailSender) to the lead's address,
    // then logs it as an Email activity with the Subject set — distinct from
    // LogActivity above, which only ever records a manual note and never sends
    // anything. IEmailSender itself never throws for a transport failure (see
    // PersistingEmailSender): it records the failure in the Communications log
    // and this still logs the activity, same as a real email client would still
    // show the message in Sent even if it later bounced.
    [HttpPost("{id:guid}/send-email")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<Guid>> SendEmail(Guid id, SendLeadEmailRequest body, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(body.Subject))
            throw new DomainException("Subject is required.");

        var lead = await _mediator.Send(new GetLeadQuery(id), cancellationToken);
        if (lead is null)
            return NotFound();

        await _emailSender.SendAsync(lead.Email, body.Subject, body.Body, cancellationToken, context: "crm.lead_emailed");

        var activityId = await _mediator.Send(
            new LogActivityForLeadCommand(id, ActivityType.Email, body.Body, DateTime.UtcNow, body.Subject, _currentUserContext.UserId), cancellationToken);
        return Ok(activityId);
    }

    [HttpPost]
    [RequirePermission("Lead.Create")]
    public async Task<ActionResult<Guid>> Create(CreateLeadCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateLeadRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(
            new UpdateLeadCommand(id, body.FirstName, body.LastName, body.Company, body.Email, body.Phone, body.Source, body.CampaignName),
            cancellationToken);
        return NoContent();
    }

    // Returns up to 5 leads that share the same email or phone so the caller can
    // warn the user before creating a duplicate. Email match is exact (case-insensitive);
    // phone match is exact. Either param may be omitted — both empty returns nothing.
    [HttpGet("check-duplicate")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<LeadDto>>> CheckDuplicate(
        [FromQuery] string? email, [FromQuery] string? phone, CancellationToken cancellationToken)
    {
        var all = await _mediator.Send(new GetLeadsQuery(), cancellationToken);
        var matches = all.Where(l =>
            (!string.IsNullOrWhiteSpace(email) && string.Equals(l.Email, email.Trim(), StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrWhiteSpace(phone) && l.Phone != null && l.Phone == phone.Trim()))
            .Take(5).ToList();
        return Ok(matches);
    }

    [HttpPost("{id:guid}/contact")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> MarkContacted(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new MarkLeadContactedCommand(id), cancellationToken);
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

    [HttpPut("{id:guid}/owner")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Reassign(Guid id, ReassignLeadRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReassignLeadCommand(id, body.NewOwnerId), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/opportunities")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<OpportunityDto>>> GetOpportunities(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetOpportunitiesForLeadQuery(id), cancellationToken));

    [HttpGet("{id:guid}/broadcasts")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<ContactBroadcastDto>>> GetBroadcasts(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetBroadcastsForLeadQuery(id), cancellationToken));

    [HttpPut("{id:guid}/follow-up")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> SetFollowUp(Guid id, SetFollowUpLeadRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SetFollowUpForLeadCommand(id, body.FollowUpAt), cancellationToken);
        return NoContent();
    }

    [HttpPost("import")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<ImportLeadsResult>> Import(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file provided.");
        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Only CSV files are supported.");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var result = await _mediator.Send(new ImportLeadsCommand(ms.ToArray()), ct);
        return Ok(result);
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

public record UpdateLeadRequest(string FirstName, string LastName, string Company, string Email, string? Phone, LeadSource Source, string? CampaignName = null);

public record LogLeadActivityRequest(ActivityType Type, string Notes, DateTime OccurredAt);

public record SendLeadEmailRequest(string Subject, string Body);

public record ReassignLeadRequest(Guid? NewOwnerId);
public record SetFollowUpLeadRequest(DateTime? FollowUpAt);
public record UpdateNoteRequest(string Notes);
