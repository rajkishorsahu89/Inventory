namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public interface IJobPostingReadService
{
    Task<IReadOnlyList<JobPostingDto>> GetAll(CancellationToken cancellationToken);
    Task<JobPostingDto?> GetById(Guid id, CancellationToken cancellationToken);
}
