using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Recruitment;

// One candidate's pipeline against one job posting. A candidate applying to two
// postings is two JobApplication rows — the pipeline position (Stage) is a
// property of the application, not the candidate.
public class JobApplication : Entity
{
    private static readonly JobApplicationStage[] NonTerminalStagesInOrder =
    [
        JobApplicationStage.Applied, JobApplicationStage.Screening, JobApplicationStage.Interview, JobApplicationStage.Offer
    ];

    public Guid JobPostingId { get; private set; }
    public Guid CandidateId { get; private set; }
    public JobApplicationStage Stage { get; private set; }
    public string? Notes { get; private set; }
    public string? RejectedReason { get; private set; }
    public Guid? HiredEmployeeId { get; private set; }
    public DateTimeOffset AppliedAt { get; private set; }
    public DateTimeOffset StageUpdatedAt { get; private set; }

    private JobApplication()
    {
        // EF Core
    }

    public static JobApplication Create(Guid tenantId, Guid jobPostingId, Guid candidateId)
    {
        var now = DateTimeOffset.UtcNow;
        return new JobApplication
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            JobPostingId = jobPostingId,
            CandidateId = candidateId,
            Stage = JobApplicationStage.Applied,
            AppliedAt = now,
            StageUpdatedAt = now
        };
    }

    public void AdvanceStage(JobApplicationStage newStage, string? notes)
    {
        if (Stage is JobApplicationStage.Hired or JobApplicationStage.Rejected)
            throw new DomainException($"This application is already {Stage.ToString().ToLowerInvariant()} and cannot move further.");

        var currentIndex = Array.IndexOf(NonTerminalStagesInOrder, Stage);
        var newIndex = Array.IndexOf(NonTerminalStagesInOrder, newStage);
        if (newIndex < 0)
            throw new DomainException("Use Hire or Reject to move to a terminal stage.");
        if (newIndex <= currentIndex)
            throw new DomainException("A candidate can only move forward in the pipeline.");

        Stage = newStage;
        Notes = notes ?? Notes;
        StageUpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(string? reason)
    {
        if (Stage is JobApplicationStage.Hired or JobApplicationStage.Rejected)
            throw new DomainException($"This application is already {Stage.ToString().ToLowerInvariant()}.");

        Stage = JobApplicationStage.Rejected;
        RejectedReason = reason;
        StageUpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Hire(Guid employeeId)
    {
        if (Stage is JobApplicationStage.Hired or JobApplicationStage.Rejected)
            throw new DomainException($"This application is already {Stage.ToString().ToLowerInvariant()}.");

        Stage = JobApplicationStage.Hired;
        HiredEmployeeId = employeeId;
        StageUpdatedAt = DateTimeOffset.UtcNow;
    }
}
