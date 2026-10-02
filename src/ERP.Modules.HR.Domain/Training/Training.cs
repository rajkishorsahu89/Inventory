using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Training;

public class Training : Entity
{
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? Category { get; private set; }
    public int? DurationHours { get; private set; }
    public TrainingStatus Status { get; private set; }
    public DateOnly? ScheduledDate { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Training() { }

    public static Training Create(Guid tenantId, string title, string? description, string? category, int? durationHours, DateOnly? scheduledDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Training title is required.");

        return new Training
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Title = title.Trim(),
            Description = description?.Trim(),
            Category = category?.Trim(),
            DurationHours = durationHours,
            ScheduledDate = scheduledDate,
            Status = TrainingStatus.Draft,
            CreatedAt = DateTimeOffset.UtcNow,
        };
    }

    public void Publish()
    {
        if (Status != TrainingStatus.Draft)
            throw new DomainException("Only draft trainings can be published.");
        Status = TrainingStatus.Published;
    }

    public void Archive()
    {
        if (Status == TrainingStatus.Archived)
            throw new DomainException("Training is already archived.");
        Status = TrainingStatus.Archived;
    }

    public void Update(string title, string? description, string? category, int? durationHours, DateOnly? scheduledDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Training title is required.");
        Title = title.Trim();
        Description = description?.Trim();
        Category = category?.Trim();
        DurationHours = durationHours;
        ScheduledDate = scheduledDate;
    }
}
