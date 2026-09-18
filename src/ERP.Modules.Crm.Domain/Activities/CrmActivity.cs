using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Activities;

// A logged call/email/note/meeting against an Opportunity — the sales-rep-facing
// "what happened" trail a pipeline needs beyond just the stage. Append-only by
// design (no Update/Delete, same as TenantActivityLog in ERP.Platform): a log
// entry is a record of what was done, not something to go back and edit.
public class CrmActivity : Entity
{
    public Guid OpportunityId { get; private set; }
    public ActivityType Type { get; private set; }
    public string Notes { get; private set; } = null!;
    public DateTime OccurredAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private CrmActivity()
    {
        // EF Core
    }

    public static CrmActivity Create(Guid tenantId, Guid opportunityId, ActivityType type, string notes, DateTime occurredAt)
    {
        if (string.IsNullOrWhiteSpace(notes))
            throw new DomainException("Notes are required.");

        return new CrmActivity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OpportunityId = opportunityId,
            Type = type,
            Notes = notes,
            OccurredAt = occurredAt,
            CreatedAt = DateTime.UtcNow
        };
    }
}
