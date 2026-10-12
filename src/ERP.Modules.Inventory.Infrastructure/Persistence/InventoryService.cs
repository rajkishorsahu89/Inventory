using ERP.Modules.Inventory.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence;

public class InventoryService : IInventoryService
{
    private readonly InventoryDbContext _db;

    public InventoryService(InventoryDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProductDto>> GetAll(CancellationToken ct)
    {
        var products = await _db.Products.AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
        return products.Select(ToDto).ToList();
    }

    public async Task<ProductDto?> GetById(Guid id, CancellationToken ct)
    {
        var p = await _db.Products.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
        return p is null ? null : ToDto(p);
    }

    public async Task<Guid> Create(Guid tenantId, CreateProductRequest request, CancellationToken ct)
    {
        var product = Product.Create(tenantId, request.Name, request.Sku, request.Category, request.Description, request.UnitPrice, request.ReorderLevel, request.Unit);
        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);
        return product.Id;
    }

    public async Task Update(Guid id, UpdateProductRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Product not found.");
        product.Update(request.Name, request.Category, request.Description, request.UnitPrice, request.ReorderLevel, request.Unit);
        await _db.SaveChangesAsync(ct);
    }

    public async Task AdjustStock(Guid id, AdjustStockRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Product not found.");

        var tenantId = product.TenantId;
        var delta = request.MovementType == "Out" ? -Math.Abs(request.Quantity) : Math.Abs(request.Quantity);
        product.AdjustStock(delta);

        var movement = StockMovement.Create(tenantId, id, request.MovementType, request.Quantity, request.Note);
        _db.StockMovements.Add(movement);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct);
        if (product is null) return;
        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetMovements(Guid productId, CancellationToken ct)
    {
        var rows = await _db.StockMovements.AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.OccurredAt)
            .Take(50)
            .ToListAsync(ct);
        return rows.Select(m => new StockMovementDto(m.Id, m.ProductId, m.MovementType, m.Quantity, m.Note, m.OccurredAt)).ToList();
    }

    private static ProductDto ToDto(Product p)
        => new(p.Id, p.Name, p.Sku, p.Category, p.Description, p.UnitPrice, p.ReorderLevel, p.CurrentStock, p.Unit, p.IsActive, p.CreatedAt);
}
