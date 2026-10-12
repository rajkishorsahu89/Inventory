using ERP.Modules.Assets.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Assets.Infrastructure.Persistence;

public class AssetService : IAssetService
{
    private readonly AssetsDbContext _db;

    public AssetService(AssetsDbContext db) => _db = db;

    public async Task<IReadOnlyList<AssetDto>> GetAssets(CancellationToken ct)
    {
        var assets = await _db.Assets.AsNoTracking()
            .OrderBy(a => a.AssetCode)
            .ToListAsync(ct);
        return assets.Select(ToDto).ToList();
    }

    public async Task<AssetDto?> GetAsset(Guid id, CancellationToken ct)
    {
        var a = await _db.Assets.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, ct);
        return a is null ? null : ToDto(a);
    }

    public async Task<Guid> CreateAsset(Guid tenantId, CreateAssetRequest request, CancellationToken ct)
    {
        var count = await _db.Assets
            .IgnoreQueryFilters()
            .CountAsync(a => a.TenantId == tenantId, ct);
        var assetCode = $"ASSET-{(count + 1):D4}";

        var asset = Asset.Create(
            tenantId,
            assetCode,
            request.Name,
            request.Category,
            request.PurchaseDate,
            request.PurchaseCost,
            request.UsefulLifeYears,
            request.DepreciationMethod,
            request.Location,
            request.AssignedTo,
            request.Notes);

        _db.Assets.Add(asset);
        await _db.SaveChangesAsync(ct);
        return asset.Id;
    }

    public async Task UpdateAsset(Guid id, UpdateAssetRequest request, CancellationToken ct)
    {
        var asset = await _db.Assets.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Asset not found.");
        asset.Update(
            request.Name,
            request.Category,
            request.PurchaseDate,
            request.PurchaseCost,
            request.UsefulLifeYears,
            request.DepreciationMethod,
            request.Location,
            request.AssignedTo,
            request.Status,
            request.Notes);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DisposeAsset(Guid id, CancellationToken ct)
    {
        var asset = await _db.Assets.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Asset not found.");
        asset.Dispose();
        await _db.SaveChangesAsync(ct);
    }

    public async Task RecordDepreciation(Guid id, RecordDepreciationRequest request, CancellationToken ct)
    {
        var asset = await _db.Assets.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Asset not found.");

        asset.ApplyDepreciation(request.Amount);

        var depreciation = AssetDepreciation.Create(
            asset.TenantId,
            id,
            request.PeriodYear,
            request.PeriodMonth,
            request.Amount,
            asset.CurrentValue,
            request.Notes);

        _db.AssetDepreciations.Add(depreciation);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AssetDepreciationDto>> GetDepreciations(Guid assetId, CancellationToken ct)
    {
        var rows = await _db.AssetDepreciations.AsNoTracking()
            .Where(d => d.AssetId == assetId)
            .OrderByDescending(d => d.PeriodYear)
            .ThenByDescending(d => d.PeriodMonth)
            .ToListAsync(ct);
        return rows.Select(d => new AssetDepreciationDto(
            d.Id, d.AssetId, d.PeriodYear, d.PeriodMonth,
            d.Amount, d.ClosingValue, d.Notes, d.RecordedAt)).ToList();
    }

    private static AssetDto ToDto(Asset a)
        => new(a.Id, a.AssetCode, a.Name, a.Category, a.PurchaseDate, a.PurchaseCost,
               a.UsefulLifeYears, a.DepreciationMethod, a.CurrentValue,
               a.Location, a.AssignedTo, a.Status, a.Notes, a.CreatedAt);
}
