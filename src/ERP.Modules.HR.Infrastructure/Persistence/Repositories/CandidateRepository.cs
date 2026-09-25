using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class CandidateRepository : ICandidateRepository
{
    private readonly HrDbContext _db;

    public CandidateRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Candidate?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Candidates.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Candidate?> GetByEmail(string email, CancellationToken cancellationToken)
        => _db.Candidates.SingleOrDefaultAsync(c => c.Email == email, cancellationToken);

    public Task Add(Candidate candidate, CancellationToken cancellationToken)
    {
        _db.Candidates.Add(candidate);
        return Task.CompletedTask;
    }
}
