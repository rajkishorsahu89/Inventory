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
            .Select(c => new CandidateDto(c.Id, c.FirstName, c.LastName, c.Email, c.Phone, c.ResumeFileName, c.CreatedAt))
            .ToListAsync(cancellationToken);
}
