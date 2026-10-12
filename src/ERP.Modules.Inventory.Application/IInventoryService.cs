namespace ERP.Modules.Inventory.Application;

public record ProductDto(
    Guid Id, string Name, string Sku, string? Category, string? Description,
    decimal UnitPrice, int ReorderLevel, int CurrentStock, string Unit, bool IsActive, DateTime CreatedAt);

public record StockMovementDto(Guid Id, Guid ProductId, string MovementType, int Quantity, string? Note, DateTime OccurredAt);

public record CreateProductRequest(string Name, string Sku, string? Category, string? Description, decimal UnitPrice, int ReorderLevel, string Unit);
public record UpdateProductRequest(string Name, string? Category, string? Description, decimal UnitPrice, int ReorderLevel, string Unit);
public record AdjustStockRequest(string MovementType, int Quantity, string? Note);

public interface IInventoryService
{
    Task<IReadOnlyList<ProductDto>> GetAll(CancellationToken ct);
    Task<ProductDto?> GetById(Guid id, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, CreateProductRequest request, CancellationToken ct);
    Task Update(Guid id, UpdateProductRequest request, CancellationToken ct);
    Task AdjustStock(Guid id, AdjustStockRequest request, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
    Task<IReadOnlyList<StockMovementDto>> GetMovements(Guid productId, CancellationToken ct);
}
