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

    public async Task<IReadOnlyList<ApplicationSourceSummaryDto>> GetSourceSummary(CancellationToken cancellationToken)
    {
        // EF Core can't translate a GroupBy projected straight into the DTO's
        // constructor (a conditional Count alongside a plain Count in the same
        // Select isn't translatable) — group into a plain anonymous shape SQL can
        // express, materialize, then map to the DTO client-side.
        var rows = await _db.JobApplications
            .AsNoTracking()
            .GroupBy(a => a.Source)
            .Select(g => new
            {
                Source = g.Key,
                Total = g.Count(),
                Hired = g.Count(a => a.Stage == JobApplicationStage.Hired)
            })
            .OrderByDescending(s => s.Total)
            .ToListAsync(cancellationToken);

        return rows.Select(r => new ApplicationSourceSummaryDto(r.Source.ToString(), r.Total, r.Hired)).ToList();
    }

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
               a.Source.ToString(),
               a.SourceDetail,
               a.Notes,
               a.RejectedReason,
               a.HiredEmployeeId,
               a.AppliedAt,
               a.StageUpdatedAt);
}
