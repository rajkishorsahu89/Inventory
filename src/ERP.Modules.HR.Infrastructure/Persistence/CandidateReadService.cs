using ERP.Modules.HR.Application.Recruitment.Candidates;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class CandidateReadService : ICandidateReadService
{
    private readonly HrDbContext _db;

    public CandidateReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CandidateDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Candidates
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CandidateDto(
                c.Id, c.FirstName, c.LastName, c.Email, c.Phone, c.ResumeFileName, c.CreatedAt,
                _db.JobApplications
                    .Where(a => a.CandidateId == c.Id)
                    .OrderByDescending(a => a.StageUpdatedAt)
                    .Select(a => new CandidateApplicationSummary(
                        _db.JobPostings.Where(j => j.Id == a.JobPostingId).Select(j => j.Title).FirstOrDefault() ?? "",
                        a.Stage.ToString()))
                    .ToList()))
            .ToListAsync(cancellationToken);
}
