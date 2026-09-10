using ERP.Modules.Crm.Domain.Opportunities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class OpportunityRepository : IOpportunityRepository
{
    private readonly CrmDbContext _db;

    public OpportunityRepository(CrmDbContext db)
    {
        _db = db;
    }

    public Task<Opportunity?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Opportunities.SingleOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task Add(Opportunity opportunity, CancellationToken cancellationToken)
    {
        _db.Opportunities.Add(opportunity);
        return Task.CompletedTask;
    }
}
