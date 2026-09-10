using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class OpportunityReadService : IOpportunityReadService
{
    private readonly CrmDbContext _db;

    public OpportunityReadService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<OpportunityDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Opportunities
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OpportunityDto(
                o.Id, o.ContactId, o.Title, o.EstimatedValue, o.Stage.ToString(), o.ExpectedCloseDate, o.CreatedAt))
            .ToListAsync(cancellationToken);
}
