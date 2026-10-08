using ERP.Modules.Crm.Domain.CannedResponses;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class CannedResponseRepository : ICannedResponseRepository
{
    private readonly CrmDbContext _db;
    public CannedResponseRepository(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<CannedResponse>> GetAllAsync(CancellationToken ct)
        => await _db.CannedResponses.ToListAsync(ct);

    public Task<CannedResponse?> GetByIdAsync(Guid id, CancellationToken ct)
        => _db.CannedResponses.FirstOrDefaultAsync(x => x.Id == id, ct);

    public void Add(CannedResponse response) => _db.CannedResponses.Add(response);
    public void Remove(CannedResponse response) => _db.CannedResponses.Remove(response);
}
