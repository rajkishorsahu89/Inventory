using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Performance;

// Employee-owned — an employee sets their own goals (Goal.ManageOwn); a manager
// only ever reads them (Goal.ViewTeam), same shape as ESS attendance/leave being
// self-service with the manager just observing via Team.*.
public class Goal : Entity
{
    public Guid EmployeeId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public GoalStatus Status { get; private set; }
    public int ProgressPercent { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Goal()
    {
        // EF Core
    }

    public static Goal Create(Guid tenantId, Guid employeeId, string title, string? description, DateOnly? dueDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Goal title is required.");

        var now = DateTimeOffset.UtcNow;
        return new Goal
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Title = title,
            Description = description,
            DueDate = dueDate,
            Status = GoalStatus.NotStarted,
            ProgressPercent = 0,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void UpdateProgress(int progressPercent)
    {
        if (progressPercent is < 0 or > 100)
            throw new DomainException("Progress must be between 0 and 100.");
        if (Status is GoalStatus.Completed or GoalStatus.Cancelled)
            throw new DomainException($"This goal is already {Status.ToString().ToLowerInvariant()}.");

        ProgressPercent = progressPercent;
        Status = progressPercent switch
        {
            0 => GoalStatus.NotStarted,
            100 => GoalStatus.Completed,
            _ => GoalStatus.InProgress
        };
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        if (Status is GoalStatus.Completed or GoalStatus.Cancelled)
            throw new DomainException($"This goal is already {Status.ToString().ToLowerInvariant()}.");

        Status = GoalStatus.Cancelled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
