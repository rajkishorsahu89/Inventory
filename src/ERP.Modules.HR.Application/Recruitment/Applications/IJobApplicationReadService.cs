namespace ERP.Modules.HR.Application.Recruitment.Applications;

public interface IJobApplicationReadService
{
    Task<IReadOnlyList<JobApplicationDto>> GetForJobPosting(Guid jobPostingId, CancellationToken cancellationToken);
    Task<IReadOnlyList<JobApplicationDto>> GetForCandidate(Guid candidateId, CancellationToken cancellationToken);
}
