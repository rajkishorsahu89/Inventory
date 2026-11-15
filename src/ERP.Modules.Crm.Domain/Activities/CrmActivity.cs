using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Activities;

// A logged call/email/note/meeting against an Opportunity, Lead, or Contact — the
// sales-rep-facing "what happened" trail a pipeline needs beyond just the
// stage/status. Append-only by design (no Update/Delete, same as
// TenantActivityLog in ERP.Platform): a log entry is a record of what was done,
// not something to go back and edit.
//
// Exactly one of OpportunityId/LeadId/ContactId is ever set — same "which parent"
// shape as Contact.LeadId, just enforced here instead of left to convention, since
// this entity actually has three possible parents rather than one optional one.
public class CrmActivity : Entity
{
    public Guid? OpportunityId { get; private set; }
    public Guid? LeadId { get; private set; }
    public Guid? ContactId { get; private set; }
    public ActivityType Type { get; private set; }
    public string Notes { get; private set; } = null!;

    // Set only when this activity was created by the "send an actual email"
    // flow (see SendEmailToLeadCommand/SendEmailToContactCommand) — a manually
    // logged Email-type note (someone recording that they emailed the contact
    // outside the system) has no Subject. The read side uses its presence to
    // tell a real send apart from a manual log entry, rather than a separate
    // bool that could drift out of sync with it.
    public string? Subject { get; private set; }

    public DateTime OccurredAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public Guid? AuthorId { get; private set; }

    private CrmActivity()
    {
        // EF Core
    }

    public static CrmActivity Create(Guid tenantId, Guid opportunityId, ActivityType type, string notes, DateTime occurredAt, Guid? authorId = null)
        => Build(tenantId, opportunityId, null, null, type, notes, occurredAt, null, authorId);

    public static CrmActivity CreateForLead(
        Guid tenantId, Guid leadId, ActivityType type, string notes, DateTime occurredAt, string? subject = null, Guid? authorId = null)
        => Build(tenantId, null, leadId, null, type, notes, occurredAt, subject, authorId);

    public static CrmActivity CreateForContact(
        Guid tenantId, Guid contactId, ActivityType type, string notes, DateTime occurredAt, string? subject = null, Guid? authorId = null)
        => Build(tenantId, null, null, contactId, type, notes, occurredAt, subject, authorId);

    public void UpdateNote(string notes, Guid requestingUserId)
    {
        if (Type != ActivityType.Note)
            throw new DomainException("Only notes can be edited.");
        if (AuthorId != requestingUserId)
            throw new DomainException("You can only edit your own notes.");
        if (string.IsNullOrWhiteSpace(notes))
            throw new DomainException("Notes are required.");
        Notes = notes.Trim();
    }

    private static CrmActivity Build(
        Guid tenantId, Guid? opportunityId, Guid? leadId, Guid? contactId, ActivityType type, string notes, DateTime occurredAt,
        string? subject, Guid? authorId)
    {
        if (string.IsNullOrWhiteSpace(notes))
            throw new DomainException("Notes are required.");

        return new CrmActivity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OpportunityId = opportunityId,
            LeadId = leadId,
            ContactId = contactId,
            Type = type,
            Notes = notes,
            Subject = string.IsNullOrWhiteSpace(subject) ? null : subject.Trim(),
            OccurredAt = occurredAt,
            CreatedAt = DateTime.UtcNow,
            AuthorId = authorId
        };
    }
}
