using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Broadcast;

public enum BroadcastStatus { Draft, Sending, Completed, Failed }

public class BroadcastCampaign : Entity
{
    public string Name { get; private set; } = null!;
    public string Channel { get; private set; } = null!;
    public Guid TemplateId { get; private set; }
    public string TemplateName { get; private set; } = null!;
    public BroadcastStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ScheduledAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public int TotalCount { get; private set; }
    public int SentCount { get; private set; }
    public int FailedCount { get; private set; }
    public int DeliveredCount { get; private set; }
    public int ReadCount { get; private set; }
    public string? RecurringType { get; private set; }

    private BroadcastCampaign() { }

    public static BroadcastCampaign Create(Guid tenantId, string name, string channel, Guid templateId, string templateName, int totalCount)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Name is required.");
        return new BroadcastCampaign
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            Channel = channel,
            TemplateId = templateId,
            TemplateName = templateName,
            Status = BroadcastStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            TotalCount = totalCount,
        };
    }

    public void Schedule(DateTime scheduledAt, string? recurringType = null)
    {
        if (scheduledAt <= DateTime.UtcNow)
            throw new DomainException("Scheduled time must be in the future.");
        if (Status != BroadcastStatus.Draft)
            throw new DomainException("Only draft broadcasts can be scheduled.");
        ScheduledAt = scheduledAt;
        RecurringType = recurringType;
    }

    public void MarkSending() { Status = BroadcastStatus.Sending; StartedAt = DateTime.UtcNow; }

    public void RecordSent() => SentCount++;
    public void RecordFailed() => FailedCount++;
    public void RecordDelivered() => DeliveredCount++;
    public void RecordRead() => ReadCount++;

    public void MarkCompleted()
    {
        Status = FailedCount > 0 && SentCount == 0 ? BroadcastStatus.Failed : BroadcastStatus.Completed;
        CompletedAt = DateTime.UtcNow;
    }

    public void ResetForRetry()
    {
        Status = BroadcastStatus.Draft;
        FailedCount = 0;
        CompletedAt = null;
    }
}
