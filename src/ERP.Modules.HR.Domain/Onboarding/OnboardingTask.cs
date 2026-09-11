using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Onboarding;

// One checklist item in a new hire's onboarding — either seeded automatically
// (see DefaultOnboardingTasks) when the Employee record is created, or added by
// hand later. Deliberately flat (no template/assignee model) — a small fixed
// checklist covers the real gap (a new employee is just a record today, with
// nothing tracking whether ID proof was collected or a laptop was issued)
// without building out a template editor nobody asked for.
public class OnboardingTask : Entity
{
    public Guid EmployeeId { get; private set; }
    public string Title { get; private set; } = null!;
    public OnboardingTaskCategory Category { get; private set; }
    public OnboardingTaskStatus Status { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public Guid? CompletedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private OnboardingTask()
    {
        // EF Core
    }

    public static OnboardingTask Create(Guid tenantId, Guid employeeId, string title, OnboardingTaskCategory category, DateOnly? dueDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Task title is required.");

        return new OnboardingTask
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Title = title,
            Category = category,
            Status = OnboardingTaskStatus.Pending,
            DueDate = dueDate,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Complete(Guid completedByUserId)
    {
        if (Status == OnboardingTaskStatus.Completed)
            throw new DomainException("This task is already completed.");

        Status = OnboardingTaskStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
        CompletedByUserId = completedByUserId;
    }

    public void Reopen()
    {
        if (Status == OnboardingTaskStatus.Pending)
            throw new DomainException("This task is already pending.");

        Status = OnboardingTaskStatus.Pending;
        CompletedAt = null;
        CompletedByUserId = null;
    }
}
