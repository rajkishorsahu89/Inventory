using ERP.Modules.Crm.Application.Leads.GetLeads;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class LeadReadService : ILeadReadService
{
    private readonly CrmDbContext _db;

    public LeadReadService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<LeadDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Leads
            .AsNoTracking()
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new LeadDto(
                l.Id, l.FirstName, l.LastName, l.Company, l.Email, l.Phone, l.Source.ToString(), l.Status.ToString(), l.CreatedAt, l.OwnerId, l.FollowUpAt, l.CampaignName))
            .ToListAsync(cancellationToken);

    public Task<LeadDto?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Leads
            .AsNoTracking()
            .Where(l => l.Id == id)
            .Select(l => new LeadDto(
                l.Id, l.FirstName, l.LastName, l.Company, l.Email, l.Phone, l.Source.ToString(), l.Status.ToString(), l.CreatedAt, l.OwnerId, l.FollowUpAt, l.CampaignName))
            .SingleOrDefaultAsync(cancellationToken);
}
