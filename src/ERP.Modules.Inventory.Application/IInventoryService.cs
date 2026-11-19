namespace ERP.Modules.Inventory.Application;

public record ProductDto(
    Guid Id, string Name, string Sku, string? Category, string? Description,
    decimal UnitPrice, int ReorderLevel, int CurrentStock, string Unit,
    string? HsnCode, string? Barcode, string? Location, string? ImageUrl,
    bool IsActive, DateTime CreatedAt, decimal TaxRatePercent = 0m,
    string CostingMethod = "Average", bool IsKit = false);

public record StockMovementDto(Guid Id, Guid ProductId, string ProductName, string Sku, string MovementType, int Quantity, int BalanceAfter, string? Reference, string? Warehouse, string? CreatedBy, string? Note, DateTime OccurredAt);

public record CreateProductRequest(string Name, string Sku, string? Category, string? Description, decimal UnitPrice, int ReorderLevel, string Unit, string? HsnCode = null, string? Barcode = null, string? Location = null, int InitialStock = 0, decimal TaxRatePercent = 0m, string CostingMethod = "Average", bool IsKit = false);
public record UpdateProductRequest(string Name, string? Category, string? Description, decimal UnitPrice, int ReorderLevel, string Unit, string? HsnCode = null, string? Barcode = null, string? Location = null, decimal TaxRatePercent = 0m, string CostingMethod = "Average", bool IsKit = false);
public record AdjustStockRequest(string MovementType, int Quantity, string? Note);
public record AddMovementRequest(Guid ProductId, string MovementType, int Quantity, string? Reference, string? Warehouse, string? CreatedBy, string? Note);
public record BatchAdjustItem(Guid ProductId, string MovementType, int Quantity, string? Note);
public record BulkImportProductRequest(string Name, string Sku, string? Category, decimal UnitPrice, int ReorderLevel, string Unit, int InitialStock);
public record BulkImportResult(int Created, int Skipped, List<string> Errors);

public record ProductImageDto(Guid Id, Guid ProductId, string Url, bool IsPrimary, int SortOrder, DateTime CreatedAt);

// Category master
public record CategoryDto(Guid Id, string Name, string? Description, string? Color, int SortOrder, bool IsActive, int ProductCount, DateTime CreatedAt);
public record CreateCategoryRequest(string Name, string? Description, string? Color, int SortOrder);
public record UpdateCategoryRequest(string Name, string? Description, string? Color, int SortOrder);

// Stock adjustment batches
public record StockAdjustmentBatchLineDto(Guid ProductId, string ProductName, string MovementType, int Quantity, string? Note);
public record StockAdjustmentBatchDto(Guid Id, string BatchRef, string Status, string SubmittedBy, Guid? SubmittedByUserId, string? ApprovedBy, string? RejectionReason, string[] DesignatedApprovers, DateTime SubmittedAt, DateTime? ReviewedAt, IReadOnlyList<StockAdjustmentBatchLineDto> Lines);
public record CreateAdjustmentBatchLineRequest(Guid ProductId, string ProductName, string MovementType, int Quantity, string? Note);
public record CreateAdjustmentBatchRequest(IReadOnlyList<CreateAdjustmentBatchLineRequest> Lines, string[]? NotifyApprovers = null);
public record RejectAdjustmentBatchRequest(string Reason);
public record ReassignApproversRequest(string[] Approvers);

// Stock transfers
public record StockTransferLineDto(Guid ProductId, string ProductName, int Qty);
public record StockTransferDto(Guid Id, Guid ProductId, string ProductName, string FromLocation, string ToLocation, int Qty, string Status, DateTime TransferDate, string? Notes, IReadOnlyList<StockTransferLineDto>? Lines = null);
public record CreateStockTransferLineRequest(Guid ProductId, string ProductName, int Qty);
public record CreateStockTransferRequest(Guid ProductId, string ProductName, string FromLocation, string ToLocation, int Qty, string? Notes, IReadOnlyList<CreateStockTransferLineRequest>? Lines = null);

// Supplier products
public record SupplierProductDto(Guid Id, Guid SupplierId, string SupplierName, Guid ProductId, string ProductName, string Sku, string? SupplierSku, decimal UnitPrice, int LeadTimeDays, bool IsPreferred);
public record CreateSupplierProductRequest(Guid SupplierId, string SupplierName, Guid ProductId, string ProductName, string Sku, string? SupplierSku, decimal UnitPrice, int LeadTimeDays, bool IsPreferred);
public record UpdateSupplierProductRequest(string? SupplierSku, decimal UnitPrice, int LeadTimeDays, bool IsPreferred);

// Warehouses
public record WarehouseDto(Guid Id, string Code, string Name, string? Description, bool IsActive, DateTime CreatedAt);
public record CreateWarehouseRequest(string Code, string Name, string? Description);
public record UpdateWarehouseRequest(string Code, string Name, string? Description, bool IsActive);

// Stock valuation
public record StockValuationLineDto(Guid ProductId, string ProductName, string Sku, int CurrentStock, decimal AverageCost, decimal TotalValue);

// Serial / lot tracking
public record StockLotDto(Guid Id, Guid ProductId, string ProductName, string LotNumber, string? SerialNumber, int Qty, int RemainingQty, DateTime? ExpiryDate, DateTime CreatedAt);
public record CreateStockLotRequest(Guid ProductId, string LotNumber, string? SerialNumber, int Qty, DateTime? ExpiryDate);

// Product variants
public record ProductVariantDto(Guid Id, Guid GroupId, Guid ProductId, string Sku, Dictionary<string, string> AttributeValues, decimal? UnitPrice, int CurrentStock, bool IsActive, DateTime CreatedAt);
public record ProductVariantGroupDto(Guid Id, Guid ProductId, string ProductName, string[] AttributeNames, DateTime CreatedAt, IReadOnlyList<ProductVariantDto> Variants);
public record CreateVariantGroupRequest(Guid ProductId, string[] AttributeNames);
public record CreateProductVariantRequest(string Sku, Dictionary<string, string> AttributeValues, decimal? UnitPrice);
public record UpdateProductVariantRequest(string Sku, decimal? UnitPrice, bool IsActive, Dictionary<string, string>? AttributeValues = null);

// Bin locations
public record BinLocationDto(Guid Id, Guid WarehouseId, string Code, string Name, string? Description, bool IsActive, DateTime CreatedAt);
public record CreateBinLocationRequest(Guid WarehouseId, string Code, string Name, string? Description);
public record UpdateBinLocationRequest(string Code, string Name, string? Description);

// Product kitting
public record ProductKitLineDto(Guid Id, Guid ComponentProductId, string ComponentProductName, string ComponentSku, int Qty);
public record ProductKitDto(Guid KitProductId, string KitProductName, IReadOnlyList<ProductKitLineDto> Lines);
public record SetKitLinesRequest(IReadOnlyList<KitLineItem> Lines);
public record KitLineItem(Guid ComponentProductId, int Qty);

// Stock aging report
public record StockAgingLineDto(Guid ProductId, string ProductName, string Sku, string? Category, int CurrentStock, decimal UnitPrice, decimal TotalValue, DateTime? LastMovementDate, int DaysSinceMovement, string AgingBucket);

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
    Task<IReadOnlyList<StockMovementDto>> GetAllMovements(int take, CancellationToken ct);
    Task<StockMovementDto> AddMovement(Guid tenantId, AddMovementRequest request, CancellationToken ct);
    Task<BulkImportResult> BulkImport(Guid tenantId, List<BulkImportProductRequest> items, CancellationToken ct);

    // Stock adjustment batches
    Task<Guid> SubmitAdjustmentBatch(Guid tenantId, string submittedBy, Guid submitterUserId, CreateAdjustmentBatchRequest request, CancellationToken ct);
    Task<IReadOnlyList<StockAdjustmentBatchDto>> GetAdjustmentBatches(CancellationToken ct);
    Task<StockAdjustmentBatchDto?> GetAdjustmentBatchById(Guid id, CancellationToken ct);
    Task ApproveAdjustmentBatch(Guid id, string approvedBy, CancellationToken ct);
    Task RejectAdjustmentBatch(Guid id, string reason, CancellationToken ct);
    Task<string[]> ReassignApprovers(Guid id, string[] approvers, CancellationToken ct);
    Task<Dictionary<Guid, string>> GetBatchStatuses(Guid[] ids, CancellationToken ct);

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

    // Warehouses
    Task<IReadOnlyList<WarehouseDto>> GetWarehouses(CancellationToken ct);
    Task<Guid> CreateWarehouse(Guid tenantId, CreateWarehouseRequest request, CancellationToken ct);
    Task UpdateWarehouse(Guid id, UpdateWarehouseRequest request, CancellationToken ct);
    Task DeleteWarehouse(Guid id, CancellationToken ct);

    // Stock valuation
    Task<IReadOnlyList<StockValuationLineDto>> GetStockValuation(CancellationToken ct);

    // Serial / lot tracking
    Task<IReadOnlyList<StockLotDto>> GetStockLots(Guid productId, CancellationToken ct);
    Task<Guid> CreateStockLot(Guid tenantId, CreateStockLotRequest request, CancellationToken ct);
    Task ConsumeStockLot(Guid id, int qty, CancellationToken ct);

    // Product variants
    Task<IReadOnlyList<ProductVariantGroupDto>> GetVariantGroups(CancellationToken ct);
    Task<ProductVariantGroupDto?> GetVariantGroupByProduct(Guid productId, CancellationToken ct);
    Task<Guid> CreateVariantGroup(Guid tenantId, CreateVariantGroupRequest request, CancellationToken ct);
    Task UpdateVariantGroupAttributes(Guid groupId, string[] attributeNames, CancellationToken ct);
    Task DeleteVariantGroup(Guid groupId, CancellationToken ct);
    Task<Guid> AddVariant(Guid tenantId, Guid groupId, CreateProductVariantRequest request, CancellationToken ct);
    Task UpdateVariant(Guid variantId, UpdateProductVariantRequest request, CancellationToken ct);
    Task DeleteVariant(Guid variantId, CancellationToken ct);
    Task AdjustVariantStock(Guid variantId, AdjustStockRequest request, CancellationToken ct);

    // Bin locations
    Task<IReadOnlyList<BinLocationDto>> GetBinLocations(Guid warehouseId, CancellationToken ct);
    Task<Guid> CreateBinLocation(Guid tenantId, CreateBinLocationRequest request, CancellationToken ct);
    Task UpdateBinLocation(Guid id, UpdateBinLocationRequest request, CancellationToken ct);
    Task DeleteBinLocation(Guid id, CancellationToken ct);

    // Product kitting
    Task<ProductKitDto?> GetKitLines(Guid kitProductId, CancellationToken ct);
    Task SetKitLines(Guid tenantId, Guid kitProductId, SetKitLinesRequest request, CancellationToken ct);

    // Stock aging
    Task<IReadOnlyList<StockAgingLineDto>> GetStockAgingReport(CancellationToken ct);
}
