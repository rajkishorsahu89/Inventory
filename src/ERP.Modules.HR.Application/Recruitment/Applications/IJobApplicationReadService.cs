namespace ERP.Modules.HR.Application.Recruitment.Applications;

public interface IJobApplicationReadService
{
    Task<JobApplicationDto?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<JobApplicationDto>> GetForJobPosting(Guid jobPostingId, CancellationToken cancellationToken);
    Task<IReadOnlyList<JobApplicationDto>> GetForCandidate(Guid candidateId, CancellationToken cancellationToken);
}
