using ERP.Modules.HR.Domain.Performance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class PerformanceReviewRepository : IPerformanceReviewRepository
{
    private readonly HrDbContext _db;

    public PerformanceReviewRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(PerformanceReview review, CancellationToken cancellationToken)
    {
        _db.PerformanceReviews.Add(review);
        return Task.CompletedTask;
    }

    public Task<PerformanceReview?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.PerformanceReviews.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
}
