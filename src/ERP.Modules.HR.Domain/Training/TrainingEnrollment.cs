using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Training;

public class TrainingEnrollment : Entity
{
    public Guid TrainingId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public EnrollmentStatus Status { get; private set; }
    public DateTimeOffset EnrolledAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public int? Score { get; private set; }
    public string? Notes { get; private set; }

    private TrainingEnrollment() { }

    public static TrainingEnrollment Create(Guid tenantId, Guid trainingId, Guid employeeId)
    {
        return new TrainingEnrollment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            TrainingId = trainingId,
            EmployeeId = employeeId,
            Status = EnrollmentStatus.Enrolled,
            EnrolledAt = DateTimeOffset.UtcNow,
        };
    }

    public void Complete(int? score, string? notes)
    {
        if (Status == EnrollmentStatus.Dropped)
            throw new DomainException("Cannot complete a dropped enrollment.");
        if (score is < 0 or > 100)
            throw new DomainException("Score must be between 0 and 100.");
        Status = EnrollmentStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
        Score = score;
        Notes = notes?.Trim();
    }

    public void Drop()
    {
        if (Status == EnrollmentStatus.Completed)
            throw new DomainException("Cannot drop a completed enrollment.");
        Status = EnrollmentStatus.Dropped;
    }
}
