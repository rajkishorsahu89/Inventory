namespace ERP.Modules.HR.Domain.Recruitment;

public interface IJobApplicationRepository
{
    Task<JobApplication?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsForCandidateAndPosting(Guid candidateId, Guid jobPostingId, CancellationToken cancellationToken);
    Task Add(JobApplication application, CancellationToken cancellationToken);
}
