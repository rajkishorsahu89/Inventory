using ERP.Modules.HR.Application.Recruitment.Applications;
using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class JobApplicationReadService : IJobApplicationReadService
{
    private readonly HrDbContext _db;

    public JobApplicationReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<JobApplicationDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.JobApplications.AsNoTracking().Where(a => a.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<JobApplicationDto>> GetForJobPosting(Guid jobPostingId, CancellationToken cancellationToken)
        => await Project(_db.JobApplications.AsNoTracking().Where(a => a.JobPostingId == jobPostingId).OrderBy(a => a.AppliedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<JobApplicationDto>> GetForCandidate(Guid candidateId, CancellationToken cancellationToken)
        => await Project(_db.JobApplications.AsNoTracking().Where(a => a.CandidateId == candidateId).OrderByDescending(a => a.AppliedAt))
            .ToListAsync(cancellationToken);

    private IQueryable<JobApplicationDto> Project(IQueryable<JobApplication> source)
        => from a in source
           join j in _db.JobPostings.AsNoTracking() on a.JobPostingId equals j.Id
           join c in _db.Candidates.AsNoTracking() on a.CandidateId equals c.Id
           select new JobApplicationDto(
               a.Id,
               a.JobPostingId,
               j.Title,
               a.CandidateId,
               c.FirstName + " " + c.LastName,
               c.Email,
               a.Stage.ToString(),
               a.Notes,
               a.RejectedReason,
               a.HiredEmployeeId,
               a.AppliedAt,
               a.StageUpdatedAt);
}
