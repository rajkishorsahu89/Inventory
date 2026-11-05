using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class OfferRepository : IOfferRepository
{
    private readonly HrDbContext _db;

    public OfferRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Offer?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Offers.SingleOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task<Offer?> GetByJobApplicationId(Guid jobApplicationId, CancellationToken cancellationToken)
        => _db.Offers.SingleOrDefaultAsync(o => o.JobApplicationId == jobApplicationId, cancellationToken);

    public Task Add(Offer offer, CancellationToken cancellationToken)
    {
        _db.Offers.Add(offer);
        return Task.CompletedTask;
    }
}
