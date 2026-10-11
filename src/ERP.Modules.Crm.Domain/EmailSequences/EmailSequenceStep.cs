using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.EmailSequences;

public class EmailSequenceStep : Entity
{
    public Guid SequenceId { get; private set; }
    public int DayOffset { get; private set; }
    public string Subject { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private EmailSequenceStep() { }

    internal static EmailSequenceStep Create(Guid tenantId, Guid sequenceId, int dayOffset, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(subject))
            throw new DomainException("Step subject is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Step body is required.");

        return new EmailSequenceStep
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SequenceId = sequenceId,
            DayOffset = dayOffset,
            Subject = subject.Trim(),
            Body = body.Trim(),
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void Update(int dayOffset, string subject, string body)
    {
        DayOffset = dayOffset;
        Subject = subject.Trim();
        Body = body.Trim();
    }
}
