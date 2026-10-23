namespace ERP.Modules.Inventory.Application;

public record ProductDto(
    Guid Id, string Name, string Sku, string? Category, string? Description,
    decimal UnitPrice, int ReorderLevel, int CurrentStock, string Unit,
    string? HsnCode, string? Barcode, string? Location, string? ImageUrl,
    bool IsActive, DateTime CreatedAt, decimal TaxRatePercent = 0m);

public record StockMovementDto(Guid Id, Guid ProductId, string MovementType, int Quantity, string? Note, DateTime OccurredAt);

public record CreateProductRequest(string Name, string Sku, string? Category, string? Description, decimal UnitPrice, int ReorderLevel, string Unit, string? HsnCode = null, string? Barcode = null, string? Location = null, int InitialStock = 0, decimal TaxRatePercent = 0m);
public record UpdateProductRequest(string Name, string? Category, string? Description, decimal UnitPrice, int ReorderLevel, string Unit, string? HsnCode = null, string? Barcode = null, string? Location = null, decimal TaxRatePercent = 0m);
public record AdjustStockRequest(string MovementType, int Quantity, string? Note);
public record BatchAdjustItem(Guid ProductId, string MovementType, int Quantity, string? Note);
public record BulkImportProductRequest(string Name, string Sku, string? Category, decimal UnitPrice, int ReorderLevel, string Unit, int InitialStock);
public record BulkImportResult(int Created, int Skipped, List<string> Errors);

public record ProductImageDto(Guid Id, Guid ProductId, string Url, bool IsPrimary, int SortOrder, DateTime CreatedAt);

// Category master
public record CategoryDto(Guid Id, string Name, string? Description, string? Color, int SortOrder, bool IsActive, int ProductCount, DateTime CreatedAt);
public record CreateCategoryRequest(string Name, string? Description, string? Color, int SortOrder);
public record UpdateCategoryRequest(string Name, string? Description, string? Color, int SortOrder);

// Stock transfers
public record StockTransferDto(Guid Id, Guid ProductId, string ProductName, string FromLocation, string ToLocation, int Qty, string Status, DateTime TransferDate, string? Notes);
public record CreateStockTransferRequest(Guid ProductId, string ProductName, string FromLocation, string ToLocation, int Qty, string? Notes);

// Supplier products
public record SupplierProductDto(Guid Id, Guid SupplierId, string SupplierName, Guid ProductId, string ProductName, string Sku, string? SupplierSku, decimal UnitPrice, int LeadTimeDays, bool IsPreferred);
public record CreateSupplierProductRequest(Guid SupplierId, string SupplierName, Guid ProductId, string ProductName, string Sku, string? SupplierSku, decimal UnitPrice, int LeadTimeDays, bool IsPreferred);
public record UpdateSupplierProductRequest(string? SupplierSku, decimal UnitPrice, int LeadTimeDays, bool IsPreferred);

public interface IInventoryService
{
    Task<IReadOnlyList<ProductDto>> GetAll(CancellationToken ct);
    Task<ProductDto?> GetById(Guid id, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, CreateProductRequest request, CancellationToken ct);
    Task Update(Guid id, UpdateProductRequest request, CancellationToken ct);
    Task AdjustStock(Guid id, AdjustStockRequest request, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
    Task SetImageUrl(Guid id, string? imageUrl, CancellationToken ct);
    Task<IReadOnlyList<StockMovementDto>> GetMovements(Guid productId, CancellationToken ct);
    Task<BulkImportResult> BulkImport(Guid tenantId, List<BulkImportProductRequest> items, CancellationToken ct);

    // Stock transfers
    Task<IReadOnlyList<StockTransferDto>> GetTransfers(CancellationToken ct);
    Task<Guid> CreateTransfer(Guid tenantId, CreateStockTransferRequest request, CancellationToken ct);
    Task CompleteTransfer(Guid id, CancellationToken ct);
    Task CancelTransfer(Guid id, CancellationToken ct);

    // Category master
    Task<IReadOnlyList<CategoryDto>> GetCategories(CancellationToken ct);
    Task<Guid> CreateCategory(Guid tenantId, CreateCategoryRequest request, CancellationToken ct);
    Task UpdateCategory(Guid id, UpdateCategoryRequest request, CancellationToken ct);
    Task ToggleCategoryActive(Guid id, CancellationToken ct);
    Task DeleteCategory(Guid id, CancellationToken ct);

    // Supplier products
    Task<IReadOnlyList<SupplierProductDto>> GetSupplierProducts(CancellationToken ct);
    Task<Guid> CreateSupplierProduct(Guid tenantId, CreateSupplierProductRequest request, CancellationToken ct);
    Task UpdateSupplierProduct(Guid id, UpdateSupplierProductRequest request, CancellationToken ct);
    Task DeleteSupplierProduct(Guid id, CancellationToken ct);
    Task SetPreferredSupplier(Guid id, CancellationToken ct);

    // Product images (multi-image gallery)
    Task<IReadOnlyList<ProductImageDto>> GetProductImages(Guid productId, CancellationToken ct);
    Task<Guid> AddProductImage(Guid productId, string url, CancellationToken ct);
    Task DeleteProductImageById(Guid imageId, CancellationToken ct);
    Task SetPrimaryProductImage(Guid imageId, Guid productId, CancellationToken ct);
}
