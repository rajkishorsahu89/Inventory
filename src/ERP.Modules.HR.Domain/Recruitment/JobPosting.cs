using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Recruitment;

public class JobPosting : Entity
{
    public string Title { get; private set; } = null!;
    public Guid? DepartmentId { get; private set; }
    public Guid? DesignationId { get; private set; }
    public string? Description { get; private set; }
    public EmploymentType EmploymentType { get; private set; }
    public int PositionsCount { get; private set; }
    public JobPostingStatus Status { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    private JobPosting()
    {
        // EF Core
    }

    public static JobPosting Create(
        Guid tenantId,
        string title,
        Guid? departmentId,
        Guid? designationId,
        string? description,
        EmploymentType employmentType,
        int positionsCount)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Job title is required.");
        if (positionsCount < 1)
            throw new DomainException("There must be at least one open position.");

        return new JobPosting
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Title = title,
            DepartmentId = departmentId,
            DesignationId = designationId,
            Description = description,
            EmploymentType = employmentType,
            PositionsCount = positionsCount,
            Status = JobPostingStatus.Open,
            OpenedAt = DateTimeOffset.UtcNow
        };
    }

    public void Update(string title, Guid? departmentId, Guid? designationId, string? description, EmploymentType employmentType, int positionsCount)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Job title is required.");
        if (positionsCount < 1)
            throw new DomainException("There must be at least one open position.");

        Title = title;
        DepartmentId = departmentId;
        DesignationId = designationId;
        Description = description;
        EmploymentType = employmentType;
        PositionsCount = positionsCount;
    }

    public void Close()
    {
        if (Status == JobPostingStatus.Closed)
            throw new DomainException("This job posting is already closed.");

        Status = JobPostingStatus.Closed;
        ClosedAt = DateTimeOffset.UtcNow;
    }

    public void Reopen()
    {
        if (Status == JobPostingStatus.Open)
            throw new DomainException("This job posting is already open.");

        Status = JobPostingStatus.Open;
        ClosedAt = null;
    }
}
