using ERP.Modules.HR.Domain.Assets;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class AssetRepository : IAssetRepository
{
    private readonly HrDbContext _db;

    public AssetRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Asset?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Assets.SingleOrDefaultAsync(a => a.Id == id, cancellationToken);

    public Task<bool> ExistsWithAssetTag(string assetTag, CancellationToken cancellationToken)
        => _db.Assets.AnyAsync(a => a.AssetTag == assetTag, cancellationToken);

    public Task Add(Asset asset, CancellationToken cancellationToken)
    {
        _db.Assets.Add(asset);
        return Task.CompletedTask;
    }
}
