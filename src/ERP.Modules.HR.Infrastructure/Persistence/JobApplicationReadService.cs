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

    public async Task<IReadOnlyList<JobApplicationDto>> GetForJobPosting(Guid jobPostingId, CancellationToken cancellationToken)
        => await (
            from a in _db.JobApplications.AsNoTracking().Where(a => a.JobPostingId == jobPostingId)
            join j in _db.JobPostings.AsNoTracking() on a.JobPostingId equals j.Id
            join c in _db.Candidates.AsNoTracking() on a.CandidateId equals c.Id
            orderby a.AppliedAt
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
                a.StageUpdatedAt))
            .ToListAsync(cancellationToken);
}
