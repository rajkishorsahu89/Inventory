using ERP.Modules.Crm.Application.Activities.GetActivitiesForContact;
using ERP.Modules.Crm.Application.Broadcast.GetBroadcastsForContact;
using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using ERP.Modules.Crm.Application.Activities.LogActivityForContact;
using ERP.Modules.Crm.Application.Activities.UpdateNote;
using ERP.Modules.Crm.Application.Contacts.ActivateContact;
using ERP.Modules.Crm.Application.Contacts.BulkDeactivateContacts;
using ERP.Modules.Crm.Application.Contacts.CreateContact;
using ERP.Modules.Crm.Application.Contacts.DeactivateContact;
using ERP.Modules.Crm.Application.Contacts.GetContact;
using ERP.Modules.Crm.Application.Contacts.GetContacts;
using ERP.Modules.Crm.Application.Contacts.SetFollowUp;
using ERP.Modules.Crm.Application.Contacts.UpdateContact;
using ERP.Modules.Crm.Domain.Activities;
using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Infrastructure.Persistence;
using ERP.Platform.Audit;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/contacts")]
[Authorize]
[RequireModule("CRM")]
public class ContactsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITenantActivityLogger _activityLogger;
    private readonly IEmailSender _emailSender;
    private readonly SalesDbContext _salesDb;

    public ContactsController(
        IMediator mediator, ITenantContext tenantContext, ICurrentUserContext currentUserContext, ITenantActivityLogger activityLogger,
        IEmailSender emailSender, SalesDbContext salesDb)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _activityLogger = activityLogger;
        _emailSender = emailSender;
        _salesDb = salesDb;
    }

    [HttpGet]
    [RequirePermission("Contact.View")]
    public async Task<ActionResult<IReadOnlyList<ContactDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetContactsQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Contact.View")]
    public async Task<ActionResult<ContactDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var contact = await _mediator.Send(new GetContactQuery(id), cancellationToken);
        return contact is null ? NotFound() : Ok(contact);
    }

    [HttpGet("{id:guid}/activities")]
    [RequirePermission("Contact.View")]
    public async Task<ActionResult<IReadOnlyList<ActivityDto>>> GetActivities(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetActivitiesForContactQuery(id), cancellationToken));

    [HttpGet("{id:guid}/broadcasts")]
    [RequirePermission("Contact.View")]
    public async Task<ActionResult<IReadOnlyList<ContactBroadcastDto>>> GetBroadcasts(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetBroadcastsForContactQuery(id), cancellationToken));

    // Same reused-permission reasoning as Update/Deactivate below (no separate
    // Contact.Manage code).
    [HttpPost("{id:guid}/activities")]
    [RequirePermission("Contact.Create")]
    public async Task<ActionResult<Guid>> LogActivity(Guid id, LogContactActivityRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new LogActivityForContactCommand(id, body.Type, body.Notes, body.OccurredAt, AuthorId: _currentUserContext.UserId), cancellationToken));

    [HttpPatch("{id:guid}/activities/{activityId:guid}")]
    [RequirePermission("Contact.Create")]
    public async Task<IActionResult> UpdateNote(Guid id, Guid activityId, UpdateNoteRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateNoteCommand(activityId, body.Notes, _currentUserContext.UserId), cancellationToken);
        return NoContent();
    }

    // See LeadsController.SendEmail — same "actually send, then log with Subject
    // set" shape, just for a Contact instead of a Lead.
    [HttpPost("{id:guid}/send-email")]
    [RequirePermission("Contact.Create")]
    public async Task<ActionResult<Guid>> SendEmail(Guid id, SendContactEmailRequest body, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(body.Subject))
            throw new DomainException("Subject is required.");

        var contact = await _mediator.Send(new GetContactQuery(id), cancellationToken);
        if (contact is null)
            return NotFound();

        await _emailSender.SendAsync(contact.Email, body.Subject, body.Body, cancellationToken, context: "crm.contact_emailed");

        var activityId = await _mediator.Send(
            new LogActivityForContactCommand(id, ActivityType.Email, body.Body, DateTime.UtcNow, body.Subject, _currentUserContext.UserId), cancellationToken);
        return Ok(activityId);
    }

    [HttpPost]
    [RequirePermission("Contact.Create")]
    public async Task<ActionResult<Guid>> Create(CreateContactCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    // No separate Contact.Manage permission code exists (only Create/View) —
    // reusing Contact.Create for edit rather than adding a new code that would
    // need backfilling onto every existing org's Admin role.
    [HttpPut("{id:guid}")]
    [RequirePermission("Contact.Create")]
    public async Task<IActionResult> Update(Guid id, UpdateContactRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateContactCommand(id, body.FirstName, body.LastName, body.Email, body.Phone, body.CompanyName), cancellationToken);
        return NoContent();
    }

    // Soft state, not a delete — see Contact.IsActive. Same reused-permission
    // reasoning as Update above (no separate Contact.Manage code).
    [HttpPost("{id:guid}/deactivate")]
    [RequirePermission("Contact.Create")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeactivateContactCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "contact.deactivated", $"Deactivated contact {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [RequirePermission("Contact.Create")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ActivateContactCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "contact.activated", $"Activated contact {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/follow-up")]
    [RequirePermission("Contact.Create")]
    public async Task<IActionResult> SetFollowUp(Guid id, SetFollowUpContactRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SetFollowUpForContactCommand(id, body.FollowUpAt), cancellationToken);
        return NoContent();
    }

    [HttpPost("bulk-deactivate")]
    [RequirePermission("Contact.Create")]
    public async Task<ActionResult<int>> BulkDeactivate([FromBody] BulkDeactivateRequest body, CancellationToken cancellationToken)
    {
        var count = await _mediator.Send(new BulkDeactivateContactsCommand(body.Ids), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "contact.bulk_deactivated",
            $"Bulk-deactivated {count} contact(s).", cancellationToken);
        return Ok(count);
    }

    // Returns up to 5 contacts that share the same email or phone so the caller
    // can warn the user before creating a duplicate.
    [HttpGet("check-duplicate")]
    [RequirePermission("Contact.View")]
    public async Task<ActionResult<IReadOnlyList<ContactDto>>> CheckDuplicate(
        [FromQuery] string? email, [FromQuery] string? phone, CancellationToken cancellationToken)
    {
        var all = await _mediator.Send(new GetContactsQuery(), cancellationToken);
        var matches = all.Where(c =>
            (!string.IsNullOrWhiteSpace(email) && string.Equals(c.Email, email.Trim(), StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrWhiteSpace(phone) && c.Phone != null && c.Phone == phone.Trim()))
            .Take(5).ToList();
        return Ok(matches);
    }

    // Customer 360: pulls the contact's sales order and invoice history from the
    // Sales module by matching on email address. This is a cross-module read — the
    // CRM contacts controller queries SalesDbContext directly (same pattern used by
    // CustomerPortalController) rather than adding an application-layer boundary
    // that would just be pass-through.
    [HttpGet("{id:guid}/sales-history")]
    [RequirePermission("Contact.View")]
    public async Task<ActionResult<ContactSalesHistoryDto>> GetSalesHistory(Guid id, CancellationToken cancellationToken)
    {
        var contact = await _mediator.Send(new GetContactQuery(id), cancellationToken);
        if (contact is null) return NotFound();

        var tenantId = _tenantContext.TenantId;
        var email = contact.Email.ToLowerInvariant();

        var orders = await _salesDb.SalesOrders
            .AsNoTracking()
            .Where(o => o.TenantId == tenantId && o.CustomerEmail != null && o.CustomerEmail.ToLower() == email)
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new SalesOrderSummaryDto(
                o.Id, o.SoNumber, o.CustomerName, o.Status, o.OrderDate,
                o.Lines.Sum(l => l.Qty * l.UnitPrice + l.Qty * l.UnitPrice * l.TaxRatePercent / 100m),
                o.Currency))
            .ToListAsync(cancellationToken);

        var invoices = await _salesDb.CustomerInvoices
            .AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.CustomerEmail != null && i.CustomerEmail.ToLower() == email)
            .OrderByDescending(i => i.InvoiceDate)
            .Select(i => new InvoiceSummaryDto(
                i.Id, i.InvoiceNumber, i.InvoiceDate, i.DueDate, i.TotalAmount, i.AmountPaid, i.Status))
            .ToListAsync(cancellationToken);

        return Ok(new ContactSalesHistoryDto(orders, invoices));
    }
}

public record BulkDeactivateRequest(IReadOnlyList<Guid> Ids);

public record UpdateContactRequest(string FirstName, string LastName, string Email, string? Phone, string CompanyName);

public record LogContactActivityRequest(ActivityType Type, string Notes, DateTime OccurredAt);

public record SendContactEmailRequest(string Subject, string Body);
public record SetFollowUpContactRequest(DateTime? FollowUpAt);

public record SalesOrderSummaryDto(Guid Id, string SoNumber, string CustomerName, string Status, DateTime OrderDate, decimal Total, string Currency);
public record InvoiceSummaryDto(Guid Id, string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, decimal AmountPaid, string Status);
public record ContactSalesHistoryDto(IReadOnlyList<SalesOrderSummaryDto> Orders, IReadOnlyList<InvoiceSummaryDto> Invoices);
