namespace ERP.Modules.HR.Domain.Recruitment;

public interface IJobPostingRepository
{
    Task<JobPosting?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(JobPosting jobPosting, CancellationToken cancellationToken);
}
