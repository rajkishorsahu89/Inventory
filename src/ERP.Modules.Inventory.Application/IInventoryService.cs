namespace ERP.Modules.Inventory.Application;

public record ProductDto(
    Guid Id, string Name, string Sku, string? Category, string? Description,
    decimal UnitPrice, int ReorderLevel, int CurrentStock, string Unit, bool IsActive, DateTime CreatedAt);

public record StockMovementDto(Guid Id, Guid ProductId, string MovementType, int Quantity, string? Note, DateTime OccurredAt);

public record CreateProductRequest(string Name, string Sku, string? Category, string? Description, decimal UnitPrice, int ReorderLevel, string Unit);
public record UpdateProductRequest(string Name, string? Category, string? Description, decimal UnitPrice, int ReorderLevel, string Unit);
public record AdjustStockRequest(string MovementType, int Quantity, string? Note);
public record BatchAdjustItem(Guid ProductId, string MovementType, int Quantity, string? Note);
public record BulkImportProductRequest(string Name, string Sku, string? Category, decimal UnitPrice, int ReorderLevel, string Unit, int InitialStock);
public record BulkImportResult(int Created, int Skipped, List<string> Errors);

// Category master
public record CategoryDto(Guid Id, string Name, string? Description, string? Color, int SortOrder, bool IsActive, int ProductCount, DateTime CreatedAt);
public record CreateCategoryRequest(string Name, string? Description, string? Color, int SortOrder);
public record UpdateCategoryRequest(string Name, string? Description, string? Color, int SortOrder);

public interface IInventoryService
{
    Task<IReadOnlyList<ProductDto>> GetAll(CancellationToken ct);
    Task<ProductDto?> GetById(Guid id, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, CreateProductRequest request, CancellationToken ct);
    Task Update(Guid id, UpdateProductRequest request, CancellationToken ct);
    Task AdjustStock(Guid id, AdjustStockRequest request, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
    Task<IReadOnlyList<StockMovementDto>> GetMovements(Guid productId, CancellationToken ct);
    Task<BulkImportResult> BulkImport(Guid tenantId, List<BulkImportProductRequest> items, CancellationToken ct);

    // Category master
    Task<IReadOnlyList<CategoryDto>> GetCategories(CancellationToken ct);
    Task<Guid> CreateCategory(Guid tenantId, CreateCategoryRequest request, CancellationToken ct);
    Task UpdateCategory(Guid id, UpdateCategoryRequest request, CancellationToken ct);
    Task ToggleCategoryActive(Guid id, CancellationToken ct);
    Task DeleteCategory(Guid id, CancellationToken ct);
}
