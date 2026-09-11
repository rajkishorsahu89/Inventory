using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class JobApplicationRepository : IJobApplicationRepository
{
    private readonly HrDbContext _db;

    public JobApplicationRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<JobApplication?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.JobApplications.SingleOrDefaultAsync(a => a.Id == id, cancellationToken);

    public Task<bool> ExistsForCandidateAndPosting(Guid candidateId, Guid jobPostingId, CancellationToken cancellationToken)
        => _db.JobApplications.AnyAsync(a => a.CandidateId == candidateId && a.JobPostingId == jobPostingId, cancellationToken);

    public Task Add(JobApplication application, CancellationToken cancellationToken)
    {
        _db.JobApplications.Add(application);
        return Task.CompletedTask;
    }
}
