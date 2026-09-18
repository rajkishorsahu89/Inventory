namespace ERP.Modules.HR.Application.Recruitment.Applications;

public interface IJobApplicationReadService
{
    Task<JobApplicationDto?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<JobApplicationDto>> GetForJobPosting(Guid jobPostingId, CancellationToken cancellationToken);
    Task<IReadOnlyList<JobApplicationDto>> GetForCandidate(Guid candidateId, CancellationToken cancellationToken);

    // Org-wide, across every posting — "which channels actually produce hires" is
    // a recruiting-funnel question, not a per-posting one.
    Task<IReadOnlyList<ApplicationSourceSummaryDto>> GetSourceSummary(CancellationToken cancellationToken);
}
