using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Projects.Domain.Milestones;

public class Milestone : Entity
{
    public Guid ProjectId { get; private set; }
    public string Title { get; private set; } = null!;
    public DateOnly DueDate { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Milestone() { }

    public static Milestone Create(Guid tenantId, Guid projectId, string title, DateOnly dueDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Milestone title is required.");

        return new Milestone
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProjectId = projectId,
            Title = title,
            DueDate = dueDate,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(string title, DateOnly dueDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Milestone title is required.");
        Title = title;
        DueDate = dueDate;
    }

    public void Complete()
    {
        if (CompletedAt.HasValue)
            throw new DomainException("Milestone is already completed.");
        CompletedAt = DateTime.UtcNow;
    }
}
