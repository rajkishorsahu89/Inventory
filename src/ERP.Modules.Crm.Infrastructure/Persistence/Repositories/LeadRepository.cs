using ERP.Modules.Crm.Domain.Leads;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class LeadRepository : ILeadRepository
{
    private readonly CrmDbContext _db;

    public LeadRepository(CrmDbContext db)
    {
        _db = db;
    }

    public Task<Lead?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Leads.SingleOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task Add(Lead lead, CancellationToken cancellationToken)
    {
        _db.Leads.Add(lead);
        return Task.CompletedTask;
    }
}
