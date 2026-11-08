using ERP.Modules.HR.Domain.Performance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class PeerReviewRepository : IPeerReviewRepository
{
    private readonly HrDbContext _db;

    public PeerReviewRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(PeerReview review, CancellationToken cancellationToken)
    {
        _db.PeerReviews.Add(review);
        return Task.CompletedTask;
    }

    public Task<PeerReview?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.PeerReviews.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PeerReview>> GetByReviewId(Guid parentReviewId, CancellationToken cancellationToken)
        => await _db.PeerReviews
            .Where(r => r.ParentReviewId == parentReviewId)
            .ToListAsync(cancellationToken);
}
