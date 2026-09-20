namespace ERP.Modules.HR.Domain.Assets;

public interface IAssetRepository
{
    Task<Asset?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsWithAssetTag(string assetTag, CancellationToken cancellationToken);
    Task Add(Asset asset, CancellationToken cancellationToken);
}
