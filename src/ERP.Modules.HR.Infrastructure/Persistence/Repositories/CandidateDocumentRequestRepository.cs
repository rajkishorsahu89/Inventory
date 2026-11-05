using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class CandidateDocumentRequestRepository : ICandidateDocumentRequestRepository
{
    private readonly HrDbContext _db;

    public CandidateDocumentRequestRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<CandidateDocumentRequest?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.CandidateDocumentRequests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<CandidateDocumentRequest>> GetForCandidate(Guid candidateId, CancellationToken cancellationToken)
        => await _db.CandidateDocumentRequests
            .Where(r => r.CandidateId == candidateId)
            .OrderByDescending(r => r.RequestedAt)
            .ToListAsync(cancellationToken);

    public async Task Add(CandidateDocumentRequest request, CancellationToken cancellationToken)
        => await _db.CandidateDocumentRequests.AddAsync(request, cancellationToken);
}
