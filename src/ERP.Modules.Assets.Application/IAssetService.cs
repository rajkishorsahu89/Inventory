namespace ERP.Modules.Assets.Application;

public record AssetDto(
    Guid Id,
    string AssetCode,
    string Name,
    string? Category,
    DateTime PurchaseDate,
    decimal PurchaseCost,
    int UsefulLifeYears,
    string DepreciationMethod,
    decimal CurrentValue,
    string? Location,
    string? AssignedTo,
    string Status,
    string? Notes,
    DateTime CreatedAt);

public record AssetDepreciationDto(
    Guid Id,
    Guid AssetId,
    int PeriodYear,
    int PeriodMonth,
    decimal Amount,
    decimal ClosingValue,
    string? Notes,
    DateTime RecordedAt);

public record CreateAssetRequest(
    string Name,
    string? Category,
    DateTime PurchaseDate,
    decimal PurchaseCost,
    int UsefulLifeYears,
    string DepreciationMethod,
    string? Location,
    string? AssignedTo,
    string? Notes);

public record UpdateAssetRequest(
    string Name,
    string? Category,
    DateTime PurchaseDate,
    decimal PurchaseCost,
    int UsefulLifeYears,
    string DepreciationMethod,
    string? Location,
    string? AssignedTo,
    string Status,
    string? Notes);

public record RecordDepreciationRequest(
    int PeriodYear,
    int PeriodMonth,
    decimal Amount,
    string? Notes);

public interface IAssetService
{
    Task<IReadOnlyList<AssetDto>> GetAssets(CancellationToken ct);
    Task<AssetDto?> GetAsset(Guid id, CancellationToken ct);
    Task<Guid> CreateAsset(Guid tenantId, CreateAssetRequest request, CancellationToken ct);
    Task UpdateAsset(Guid id, UpdateAssetRequest request, CancellationToken ct);
    Task DisposeAsset(Guid id, CancellationToken ct);
    Task RecordDepreciation(Guid id, RecordDepreciationRequest request, CancellationToken ct);
    Task<IReadOnlyList<AssetDepreciationDto>> GetDepreciations(Guid assetId, CancellationToken ct);
}
