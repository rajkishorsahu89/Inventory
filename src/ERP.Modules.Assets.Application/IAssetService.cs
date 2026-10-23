namespace ERP.Modules.Assets.Application;

public record AssetCategoryDto(Guid Id, string Name, string? Description, DateTime CreatedAt);
public record CreateAssetCategoryRequest(string Name, string? Description);
public record UpdateAssetCategoryRequest(string Name, string? Description);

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
    DateTime? WarrantyExpiry,
    string? InsurancePolicyNumber,
    DateTime? InsuranceExpiry,
    Guid? HrAssetId,
    DateTime CreatedAt,
    string? DisposalReason = null,
    decimal? DisposalProceeds = null,
    DateTime? DisposedAt = null);

public record DisposeAssetRequest(
    DateTime DisposedAt,
    decimal? Proceeds,
    string? Reason);

public record RevalueAssetRequest(
    decimal NewValue,
    string? Reason);

public record AssetDepreciationDto(
    Guid Id,
    Guid AssetId,
    int PeriodYear,
    int PeriodMonth,
    decimal Amount,
    decimal ClosingValue,
    string? Notes,
    DateTime RecordedAt);

public record AssetMaintenanceDto(
    Guid Id,
    Guid AssetId,
    DateTime MaintenanceDate,
    string Description,
    string? Vendor,
    decimal Cost,
    string Status,
    DateTime? ResolvedDate,
    string? Notes,
    DateTime CreatedAt);

public record AssetAssignmentHistoryDto(
    Guid Id,
    Guid AssetId,
    string? AssignedTo,
    DateTime AssignedAt,
    DateTime? ReturnedAt);

public record ImportAssetRequest(
    string Name,
    string? Category,
    DateTime PurchaseDate,
    decimal PurchaseCost,
    int UsefulLifeYears,
    string DepreciationMethod,
    string? Location);

public record CreateAssetRequest(
    string Name,
    string? Category,
    DateTime PurchaseDate,
    decimal PurchaseCost,
    int UsefulLifeYears,
    string DepreciationMethod,
    string? Location,
    string? AssignedTo,
    string? Notes,
    DateTime? WarrantyExpiry,
    string? InsurancePolicyNumber,
    DateTime? InsuranceExpiry,
    Guid? HrAssetId);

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
    string? Notes,
    DateTime? WarrantyExpiry,
    string? InsurancePolicyNumber,
    DateTime? InsuranceExpiry,
    Guid? HrAssetId);

public record RecordDepreciationRequest(
    int PeriodYear,
    int PeriodMonth,
    decimal Amount,
    string? Notes);

public record CreateMaintenanceRequest(
    DateTime MaintenanceDate,
    string Description,
    string? Vendor,
    decimal Cost,
    string Status,
    string? Notes);

public record UpdateMaintenanceRequest(
    DateTime MaintenanceDate,
    string Description,
    string? Vendor,
    decimal Cost,
    string Status,
    string? Notes);

public record BulkDepreciationResult(int Processed, int Skipped, decimal TotalAmount);

public interface IAssetService
{
    Task<IReadOnlyList<AssetDto>> GetAssets(CancellationToken ct);
    Task<AssetDto?> GetAsset(Guid id, CancellationToken ct);
    Task<Guid> CreateAsset(Guid tenantId, CreateAssetRequest request, CancellationToken ct);
    Task UpdateAsset(Guid id, UpdateAssetRequest request, CancellationToken ct);
    Task DisposeAsset(Guid id, DisposeAssetRequest request, CancellationToken ct);
    Task RevalueAsset(Guid id, RevalueAssetRequest request, CancellationToken ct);
    Task RecordDepreciation(Guid id, RecordDepreciationRequest request, CancellationToken ct);
    Task<IReadOnlyList<AssetDepreciationDto>> GetDepreciations(Guid assetId, CancellationToken ct);
    Task<BulkDepreciationResult> BulkDepreciate(int periodYear, int periodMonth, CancellationToken ct);
    Task<int> GetDepreciationPendingCount(int periodYear, int periodMonth, CancellationToken ct);

    // Maintenance
    Task<IReadOnlyList<AssetMaintenanceDto>> GetMaintenanceLogs(Guid assetId, CancellationToken ct);
    Task<Guid> CreateMaintenanceLog(Guid tenantId, Guid assetId, CreateMaintenanceRequest request, CancellationToken ct);
    Task UpdateMaintenanceLog(Guid id, UpdateMaintenanceRequest request, CancellationToken ct);
    Task DeleteMaintenanceLog(Guid id, CancellationToken ct);

    // Assignment history
    Task<IReadOnlyList<AssetAssignmentHistoryDto>> GetAssignmentHistory(Guid assetId, CancellationToken ct);

    // Called by HR module when an IT asset linked to this fixed asset is issued / returned
    Task SyncAssignment(string assetCode, string? assignedTo, CancellationToken ct);

    Task<(int Created, List<string> Errors)> ImportAssets(Guid tenantId, IReadOnlyList<ImportAssetRequest> rows, CancellationToken ct);

    // Categories
    Task<IReadOnlyList<AssetCategoryDto>> GetCategories(CancellationToken ct);
    Task<Guid> CreateCategory(Guid tenantId, CreateAssetCategoryRequest request, CancellationToken ct);
    Task UpdateCategory(Guid id, UpdateAssetCategoryRequest request, CancellationToken ct);
    Task DeleteCategory(Guid id, CancellationToken ct);
}
