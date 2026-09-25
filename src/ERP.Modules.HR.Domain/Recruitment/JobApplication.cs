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

    // Set once at Create — how this specific application came in, not an
    // attribute of the candidate as a whole (the same person could come in via a
    // referral for one posting and a job board for another). Immutable after
    // creation; there's no "recategorize the source" action, since it's a record
    // of what actually happened, not a mutable classification.
    public ApplicationSource Source { get; private set; }
    public string? SourceDetail { get; private set; }

    public string? Notes { get; private set; }
    public string? RejectedReason { get; private set; }
    public Guid? HiredEmployeeId { get; private set; }
    public DateTimeOffset AppliedAt { get; private set; }
    public DateTimeOffset StageUpdatedAt { get; private set; }

    private JobApplication()
    {
        // EF Core
    }

    public static JobApplication Create(
        Guid tenantId, Guid jobPostingId, Guid candidateId, ApplicationSource source = ApplicationSource.Other, string? sourceDetail = null)
    {
        var now = DateTimeOffset.UtcNow;
        return new JobApplication
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            JobPostingId = jobPostingId,
            CandidateId = candidateId,
            Stage = JobApplicationStage.Applied,
            Source = source,
            SourceDetail = sourceDetail,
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
        // Hiring is the one terminal transition that isn't reached via AdvanceStage,
        // so it needs its own forward-progress rule: a candidate can only be hired
        // once they've reached the Offer stage (the application-layer handler is
        // additionally responsible for checking that the Offer itself was Accepted —
        // this entity doesn't know about the separate Offer aggregate).
        if (Stage != JobApplicationStage.Offer)
            throw new DomainException("This application must be at the Offer stage, with an accepted offer, before it can be hired.");

        Stage = JobApplicationStage.Hired;
        HiredEmployeeId = employeeId;
        StageUpdatedAt = DateTimeOffset.UtcNow;
    }
}
