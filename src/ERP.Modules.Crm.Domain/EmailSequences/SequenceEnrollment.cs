using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.EmailSequences;

public class SequenceEnrollment : Entity
{
    public Guid SequenceId { get; private set; }
    public string ContactType { get; private set; } = null!; // "Lead" | "Contact"
    public Guid ContactId { get; private set; }
    public string Status { get; private set; } = null!; // Active | Completed | Paused | Stopped
    public int CurrentStepIndex { get; private set; }
    public DateTime EnrolledAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    private SequenceEnrollment() { }

    public static SequenceEnrollment Create(Guid tenantId, Guid sequenceId, string contactType, Guid contactId)
    {
        return new SequenceEnrollment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SequenceId = sequenceId,
            ContactType = contactType,
            ContactId = contactId,
            Status = "Active",
            CurrentStepIndex = 0,
            EnrolledAt = DateTime.UtcNow,
        };
    }

    public void UpdateStatus(string status)
    {
        Status = status;
        if (status == "Completed") CompletedAt = DateTime.UtcNow;
    }

    // Advance to the next step after a step email is sent. Returns true when
    // there are more steps remaining; false when the sequence is now complete.
    public bool AdvanceStep(int totalStepCount)
    {
        CurrentStepIndex++;
        if (CurrentStepIndex >= totalStepCount)
        {
            Status = "Completed";
            CompletedAt = DateTime.UtcNow;
            return false;
        }
        return true;
    }
}
