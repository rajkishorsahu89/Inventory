using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Offboarding;

// One checklist item in a departing employee's exit — seeded automatically (see
// DefaultOffboardingTasks) when Employee.Offboard() runs, or added by hand
// afterwards. Same flat, no-template shape as OnboardingTask: Offboard() used to
// just be a status flip with nothing tracking whether the laptop came back or
// access was actually revoked.
public class OffboardingTask : Entity
{
    public Guid EmployeeId { get; private set; }
    public string Title { get; private set; } = null!;
    public OffboardingTaskCategory Category { get; private set; }
    public OffboardingTaskStatus Status { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public Guid? CompletedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private OffboardingTask()
    {
        // EF Core
    }

    public static OffboardingTask Create(Guid tenantId, Guid employeeId, string title, OffboardingTaskCategory category, DateOnly? dueDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Task title is required.");

        return new OffboardingTask
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Title = title,
            Category = category,
            Status = OffboardingTaskStatus.Pending,
            DueDate = dueDate,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Complete(Guid completedByUserId)
    {
        if (Status == OffboardingTaskStatus.Completed)
            throw new DomainException("This task is already completed.");

        Status = OffboardingTaskStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
        CompletedByUserId = completedByUserId;
    }

    public void Reopen()
    {
        if (Status == OffboardingTaskStatus.Pending)
            throw new DomainException("This task is already pending.");

        Status = OffboardingTaskStatus.Pending;
        CompletedAt = null;
        CompletedByUserId = null;
    }
}
