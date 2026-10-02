using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Performance;

// Manager-authored — created and submitted by the employee's manager
// (Review.ManageTeam, same ownership check TeamController already uses:
// employee.ManagerId must equal the caller's own Employee.Id), then
// acknowledged by the employee themselves (Review.Acknowledge).
public class PerformanceReview : Entity
{
    public Guid EmployeeId { get; private set; }
    public Guid ReviewerId { get; private set; }
    public DateOnly PeriodStart { get; private set; }
    public DateOnly PeriodEnd { get; private set; }
    public ReviewStatus Status { get; private set; }
    public int? OverallRating { get; private set; }
    public string? ManagerComments { get; private set; }
    public string? EmployeeComments { get; private set; }
    public int? SelfRating { get; private set; }
    public string? SelfComments { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public DateTimeOffset? AcknowledgedAt { get; private set; }
    public DateTimeOffset? SelfAssessedAt { get; private set; }

    private PerformanceReview()
    {
        // EF Core
    }

    public static PerformanceReview Create(
        Guid tenantId, Guid employeeId, Guid reviewerId, DateOnly periodStart, DateOnly periodEnd)
    {
        if (periodEnd < periodStart)
            throw new DomainException("Review period end cannot be before its start.");

        return new PerformanceReview
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            ReviewerId = reviewerId,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            Status = ReviewStatus.Draft,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Submit(int overallRating, string managerComments)
    {
        if (Status != ReviewStatus.Draft)
            throw new DomainException("Only a draft review can be submitted.");
        if (overallRating is < 1 or > 5)
            throw new DomainException("Overall rating must be between 1 and 5.");
        if (string.IsNullOrWhiteSpace(managerComments))
            throw new DomainException("Manager comments are required to submit a review.");

        OverallRating = overallRating;
        ManagerComments = managerComments;
        Status = ReviewStatus.Submitted;
        SubmittedAt = DateTimeOffset.UtcNow;
    }

    public void SubmitSelfAssessment(int selfRating, string? selfComments)
    {
        if (Status != ReviewStatus.Draft)
            throw new DomainException("Self-assessment can only be submitted before the manager submits their review.");
        if (selfRating is < 1 or > 5)
            throw new DomainException("Self-rating must be between 1 and 5.");

        SelfRating = selfRating;
        SelfComments = selfComments?.Trim();
        SelfAssessedAt = DateTimeOffset.UtcNow;
    }

    public void Acknowledge(string? employeeComments)
    {
        if (Status != ReviewStatus.Submitted)
            throw new DomainException("Only a submitted review can be acknowledged.");

        EmployeeComments = employeeComments;
        Status = ReviewStatus.Acknowledged;
        AcknowledgedAt = DateTimeOffset.UtcNow;
    }
}
