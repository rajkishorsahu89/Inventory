using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class JobPostingRepository : IJobPostingRepository
{
    private readonly HrDbContext _db;

    public JobPostingRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<JobPosting?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.JobPostings.SingleOrDefaultAsync(j => j.Id == id, cancellationToken);

    public Task Add(JobPosting jobPosting, CancellationToken cancellationToken)
    {
        _db.JobPostings.Add(jobPosting);
        return Task.CompletedTask;
    }
}
