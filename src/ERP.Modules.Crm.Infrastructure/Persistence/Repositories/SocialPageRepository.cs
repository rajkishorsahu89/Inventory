using ERP.Modules.Crm.Domain.SocialPages;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class SocialPageRepository : ISocialPageRepository
{
    private readonly CrmDbContext _db;

    public SocialPageRepository(CrmDbContext db) => _db = db;

    public Task<IReadOnlyList<SocialPageConnection>> GetAllAsync(CancellationToken ct) =>
        _db.SocialPageConnections.OrderBy(p => p.ConnectedAt)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<SocialPageConnection>)t.Result, ct);

    public Task<SocialPageConnection?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.SocialPageConnections.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task AddAsync(SocialPageConnection connection, CancellationToken ct) =>
        await _db.SocialPageConnections.AddAsync(connection, ct);

    public void Remove(SocialPageConnection connection) =>
        _db.SocialPageConnections.Remove(connection);
}
