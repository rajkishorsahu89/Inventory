namespace ERP.Modules.HR.Application.Assets;

public interface IAssetReadService
{
    Task<IReadOnlyList<AssetDto>> GetAll(CancellationToken cancellationToken);
    Task<IReadOnlyList<AssetDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
