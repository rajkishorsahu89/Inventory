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
        var product = Product.Create(tenantId, request.Name, request.Sku, request.Category, request.Description, request.UnitPrice, request.ReorderLevel, request.Unit, request.HsnCode, request.Barcode, request.Location, request.TaxRatePercent);
        _db.Products.Add(product);
        if (request.InitialStock > 0)
        {
            product.AdjustStock(request.InitialStock);
            _db.StockMovements.Add(StockMovement.Create(tenantId, product.Id, "In", request.InitialStock, "Opening stock"));
        }
        await _db.SaveChangesAsync(ct);
        return product.Id;
    }

    public async Task Update(Guid id, UpdateProductRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Product not found.");
        product.Update(request.Name, request.Category, request.Description, request.UnitPrice, request.ReorderLevel, request.Unit, request.HsnCode, request.Barcode, request.Location, request.TaxRatePercent);
        await _db.SaveChangesAsync(ct);
    }

    public async Task AdjustStock(Guid id, AdjustStockRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Product not found.");

        var tenantId = product.TenantId;
        var delta = request.MovementType is "Out" or "Sale" ? -Math.Abs(request.Quantity) : Math.Abs(request.Quantity);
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

    public async Task<BulkImportResult> BulkImport(Guid tenantId, List<BulkImportProductRequest> items, CancellationToken ct)
    {
        var existingSkus = await _db.Products.AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .Select(p => p.Sku.ToUpper())
            .ToListAsync(ct);
        var skuSet = new HashSet<string>(existingSkus, StringComparer.OrdinalIgnoreCase);

        int created = 0, skipped = 0;
        var errors = new List<string>();

        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Sku))
            {
                errors.Add($"Row skipped: Name and SKU are required (got Name='{item.Name}', SKU='{item.Sku}').");
                skipped++;
                continue;
            }
            if (skuSet.Contains(item.Sku))
            {
                skipped++;
                continue;
            }
            var product = Product.Create(tenantId, item.Name, item.Sku, item.Category, null, item.UnitPrice, item.ReorderLevel, item.Unit);
            _db.Products.Add(product);
            if (item.InitialStock > 0)
                _db.StockMovements.Add(StockMovement.Create(tenantId, product.Id, "In", item.InitialStock, "Import"));
            product.AdjustStock(item.InitialStock);
            skuSet.Add(item.Sku);
            created++;
        }

        if (created > 0) await _db.SaveChangesAsync(ct);
        return new BulkImportResult(created, skipped, errors);
    }

    public async Task SetImageUrl(Guid id, string? imageUrl, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Product not found.");
        product.SetImageUrl(imageUrl);
        await _db.SaveChangesAsync(ct);
    }

    private static ProductDto ToDto(Product p)
        => new(p.Id, p.Name, p.Sku, p.Category, p.Description, p.UnitPrice, p.ReorderLevel, p.CurrentStock, p.Unit, p.HsnCode, p.Barcode, p.Location, p.ImageUrl, p.IsActive, p.CreatedAt, p.TaxRatePercent);

    // Stock transfers
    public async Task<IReadOnlyList<StockTransferDto>> GetTransfers(CancellationToken ct)
    {
        var rows = await _db.StockTransfers.AsNoTracking()
            .OrderByDescending(t => t.CreatedAt).ToListAsync(ct);
        return rows.Select(t => new StockTransferDto(t.Id, t.ProductId, t.ProductName, t.FromLocation, t.ToLocation, t.Qty, t.Status, t.TransferDate, t.Notes)).ToList();
    }

    public async Task<Guid> CreateTransfer(Guid tenantId, CreateStockTransferRequest request, CancellationToken ct)
    {
        var transfer = StockTransfer.Create(tenantId, request.ProductId, request.ProductName, request.FromLocation, request.ToLocation, request.Qty, request.Notes);
        _db.StockTransfers.Add(transfer);
        await _db.SaveChangesAsync(ct);
        return transfer.Id;
    }

    public async Task CompleteTransfer(Guid id, CancellationToken ct)
    {
        var t = await _db.StockTransfers.FindAsync([id], ct) ?? throw new InvalidOperationException("Transfer not found.");
        t.Complete();
        // Record a stock-out at source and stock-in at destination
        await AdjustStock(t.ProductId, new AdjustStockRequest("Out", t.Qty, $"Transfer to {t.ToLocation}"), ct);
        await AdjustStock(t.ProductId, new AdjustStockRequest("In", t.Qty, $"Transfer from {t.FromLocation}"), ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task CancelTransfer(Guid id, CancellationToken ct)
    {
        var t = await _db.StockTransfers.FindAsync([id], ct) ?? throw new InvalidOperationException("Transfer not found.");
        t.Cancel();
        await _db.SaveChangesAsync(ct);
    }

    // Category master
    public async Task<IReadOnlyList<CategoryDto>> GetCategories(CancellationToken ct)
    {
        var categories = await _db.ProductCategories.AsNoTracking()
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .ToListAsync(ct);

        var productCounts = await _db.Products.AsNoTracking()
            .Where(p => p.Category != null)
            .GroupBy(p => p.Category!)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var countMap = productCounts.ToDictionary(x => x.Name, x => x.Count, StringComparer.OrdinalIgnoreCase);

        return categories.Select(c => new CategoryDto(
            c.Id, c.Name, c.Description, c.Color, c.SortOrder, c.IsActive,
            countMap.GetValueOrDefault(c.Name, 0), c.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateCategory(Guid tenantId, CreateCategoryRequest request, CancellationToken ct)
    {
        var category = ProductCategory.Create(tenantId, request.Name, request.Description, request.Color, request.SortOrder);
        _db.ProductCategories.Add(category);
        await _db.SaveChangesAsync(ct);
        return category.Id;
    }

    public async Task UpdateCategory(Guid id, UpdateCategoryRequest request, CancellationToken ct)
    {
        var category = await _db.ProductCategories.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Category not found.");
        var oldName = category.Name;
        category.Update(request.Name, request.Description, request.Color, request.SortOrder);
        // Keep product Category strings in sync if name changed
        if (!string.Equals(oldName, request.Name, StringComparison.OrdinalIgnoreCase))
        {
            var affected = await _db.Products.Where(p => p.Category == oldName).ToListAsync(ct);
            foreach (var p in affected)
                p.Update(p.Name, request.Name, p.Description, p.UnitPrice, p.ReorderLevel, p.Unit);
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleCategoryActive(Guid id, CancellationToken ct)
    {
        var category = await _db.ProductCategories.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Category not found.");
        category.SetActive(!category.IsActive);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteCategory(Guid id, CancellationToken ct)
    {
        var category = await _db.ProductCategories.FindAsync([id], ct);
        if (category is null) return;
        _db.ProductCategories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }

    // Supplier products
    public async Task<IReadOnlyList<SupplierProductDto>> GetSupplierProducts(CancellationToken ct)
    {
        var rows = await _db.SupplierProducts.AsNoTracking()
            .OrderBy(s => s.ProductName).ThenBy(s => s.SupplierName)
            .ToListAsync(ct);
        return rows.Select(ToSupplierProductDto).ToList();
    }

    public async Task<Guid> CreateSupplierProduct(Guid tenantId, CreateSupplierProductRequest req, CancellationToken ct)
    {
        var sp = SupplierProduct.Create(tenantId, req.SupplierId, req.SupplierName,
            req.ProductId, req.ProductName, req.Sku, req.SupplierSku, req.UnitPrice, req.LeadTimeDays, req.IsPreferred);
        if (req.IsPreferred)
            await ClearOtherPreferred(tenantId, req.ProductId, sp.Id, ct);
        _db.SupplierProducts.Add(sp);
        await _db.SaveChangesAsync(ct);
        return sp.Id;
    }

    public async Task UpdateSupplierProduct(Guid id, UpdateSupplierProductRequest req, CancellationToken ct)
    {
        var sp = await _db.SupplierProducts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Supplier product not found.");
        if (req.IsPreferred)
            await ClearOtherPreferred(sp.TenantId, sp.ProductId, id, ct);
        sp.Update(req.SupplierSku, req.UnitPrice, req.LeadTimeDays, req.IsPreferred);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteSupplierProduct(Guid id, CancellationToken ct)
    {
        var sp = await _db.SupplierProducts.FindAsync([id], ct);
        if (sp is null) return;
        _db.SupplierProducts.Remove(sp);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetPreferredSupplier(Guid id, CancellationToken ct)
    {
        var sp = await _db.SupplierProducts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Supplier product not found.");
        await ClearOtherPreferred(sp.TenantId, sp.ProductId, id, ct);
        sp.SetPreferred(true);
        await _db.SaveChangesAsync(ct);
    }

    private async Task ClearOtherPreferred(Guid tenantId, Guid productId, Guid exceptId, CancellationToken ct)
    {
        var others = await _db.SupplierProducts
            .Where(s => s.ProductId == productId && s.Id != exceptId && s.IsPreferred)
            .ToListAsync(ct);
        foreach (var o in others) o.SetPreferred(false);
    }

    private static SupplierProductDto ToSupplierProductDto(SupplierProduct s)
        => new(s.Id, s.SupplierId, s.SupplierName, s.ProductId, s.ProductName, s.Sku, s.SupplierSku, s.UnitPrice, s.LeadTimeDays, s.IsPreferred);

    // Product images
    public async Task<IReadOnlyList<ProductImageDto>> GetProductImages(Guid productId, CancellationToken ct)
    {
        var images = await _db.ProductImages.AsNoTracking()
            .Where(i => i.ProductId == productId)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt)
            .ToListAsync(ct);
        return images.Select(i => new ProductImageDto(i.Id, i.ProductId, i.Url, i.IsPrimary, i.SortOrder, i.CreatedAt)).ToList();
    }

    public async Task<Guid> AddProductImage(Guid productId, string url, CancellationToken ct)
    {
        var existing = await _db.ProductImages.Where(i => i.ProductId == productId).ToListAsync(ct);
        var image = new ProductImage
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            Url = url,
            IsPrimary = existing.Count == 0,
            SortOrder = existing.Count,
            CreatedAt = DateTime.UtcNow,
        };
        _db.ProductImages.Add(image);
        if (image.IsPrimary)
        {
            var product = await _db.Products.FindAsync([productId], ct);
            product?.SetImageUrl(url);
        }
        await _db.SaveChangesAsync(ct);
        return image.Id;
    }

    public async Task DeleteProductImageById(Guid imageId, CancellationToken ct)
    {
        var image = await _db.ProductImages.FindAsync([imageId], ct);
        if (image is null) return;
        var wasPrimary = image.IsPrimary;
        var productId = image.ProductId;
        _db.ProductImages.Remove(image);
        await _db.SaveChangesAsync(ct);
        if (wasPrimary)
        {
            var next = await _db.ProductImages.Where(i => i.ProductId == productId)
                .OrderBy(i => i.SortOrder).FirstOrDefaultAsync(ct);
            if (next is not null) { next.IsPrimary = true; await _db.SaveChangesAsync(ct); }
        }
    }

    public async Task SetPrimaryProductImage(Guid imageId, Guid productId, CancellationToken ct)
    {
        var all = await _db.ProductImages.Where(i => i.ProductId == productId).ToListAsync(ct);
        foreach (var img in all) img.IsPrimary = img.Id == imageId;
        var primary = all.FirstOrDefault(i => i.Id == imageId);
        if (primary is not null)
        {
            var product = await _db.Products.FindAsync([productId], ct);
            product?.SetImageUrl(primary.Url);
        }
        await _db.SaveChangesAsync(ct);
    }
}
