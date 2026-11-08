using ERP.Modules.HR.Domain.Performance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class ReviewTemplateRepository : IReviewTemplateRepository
{
    private readonly HrDbContext _db;

    public ReviewTemplateRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(ReviewTemplate template, CancellationToken cancellationToken)
    {
        _db.ReviewTemplates.Add(template);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ReviewTemplate>> GetAll(CancellationToken cancellationToken)
        => await _db.ReviewTemplates
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
}
