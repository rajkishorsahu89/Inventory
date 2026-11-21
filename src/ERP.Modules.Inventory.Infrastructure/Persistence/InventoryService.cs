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
            _db.StockMovements.Add(StockMovement.Create(tenantId, product.Id, "In", request.InitialStock, product.CurrentStock, null, null, null, "Opening stock"));
        }
        await _db.SaveChangesAsync(ct);
        return product.Id;
    }

    public async Task Update(Guid id, UpdateProductRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Product not found.");
        product.Update(request.Name, request.Category, request.Description, request.UnitPrice, request.ReorderLevel, request.Unit, request.HsnCode, request.Barcode, request.Location, request.TaxRatePercent, request.CostingMethod, request.IsKit);
        await _db.SaveChangesAsync(ct);
    }

    public async Task AdjustStock(Guid id, AdjustStockRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Product not found.");

        var tenantId = product.TenantId;
        var delta = request.MovementType is "Out" or "Sale" ? -Math.Abs(request.Quantity) : Math.Abs(request.Quantity);
        product.AdjustStock(delta);

        var movement = StockMovement.Create(tenantId, id, request.MovementType, request.Quantity, product.CurrentStock, null, null, null, request.Note);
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
        return await _db.StockMovements.AsNoTracking()
            .Where(m => m.ProductId == productId)
            .Join(_db.Products, m => m.ProductId, p => p.Id, (m, p) => new { m, p })
            .OrderByDescending(x => x.m.OccurredAt)
            .Take(50)
            .Select(x => new StockMovementDto(x.m.Id, x.m.ProductId, x.p.Name, x.p.Sku, x.m.MovementType, x.m.Quantity, x.m.BalanceAfter, x.m.Reference, x.m.Warehouse, x.m.CreatedBy, x.m.Note, x.m.OccurredAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetAllMovements(int take, CancellationToken ct)
    {
        return await _db.StockMovements.AsNoTracking()
            .Join(_db.Products, m => m.ProductId, p => p.Id, (m, p) => new { m, p })
            .OrderByDescending(x => x.m.OccurredAt)
            .Take(take > 0 ? take : 200)
            .Select(x => new StockMovementDto(x.m.Id, x.m.ProductId, x.p.Name, x.p.Sku, x.m.MovementType, x.m.Quantity, x.m.BalanceAfter, x.m.Reference, x.m.Warehouse, x.m.CreatedBy, x.m.Note, x.m.OccurredAt))
            .ToListAsync(ct);
    }

    public async Task<StockMovementDto> AddMovement(Guid tenantId, AddMovementRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([request.ProductId], ct)
            ?? throw new InvalidOperationException("Product not found.");
        var delta = request.MovementType is "Out" or "Sale" or "Issue" ? -Math.Abs(request.Quantity) : Math.Abs(request.Quantity);
        product.AdjustStock(delta);
        var movement = StockMovement.Create(tenantId, product.Id, request.MovementType, request.Quantity, product.CurrentStock, request.Reference, request.Warehouse, request.CreatedBy, request.Note);
        _db.StockMovements.Add(movement);
        await _db.SaveChangesAsync(ct);
        return new StockMovementDto(movement.Id, movement.ProductId, product.Name, product.Sku, movement.MovementType, movement.Quantity, movement.BalanceAfter, movement.Reference, movement.Warehouse, movement.CreatedBy, movement.Note, movement.OccurredAt);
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
            {
                product.AdjustStock(item.InitialStock);
                _db.StockMovements.Add(StockMovement.Create(tenantId, product.Id, "In", item.InitialStock, product.CurrentStock, null, null, null, "Import"));
            }
            else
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
        => new(p.Id, p.Name, p.Sku, p.Category, p.Description, p.UnitPrice, p.ReorderLevel, p.CurrentStock, p.Unit, p.HsnCode, p.Barcode, p.Location, p.ImageUrl, p.IsActive, p.CreatedAt, p.TaxRatePercent, p.CostingMethod, p.IsKit);

    // Stock adjustment batches
    public async Task<Guid> SubmitAdjustmentBatch(Guid tenantId, string submittedBy, Guid submitterUserId, CreateAdjustmentBatchRequest request, CancellationToken ct)
    {
        var seq = (await _db.StockAdjustmentBatches.CountAsync(ct)) + 1;
        var batchRef = $"ADJ-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var batch = StockAdjustmentBatch.Create(tenantId, batchRef, submittedBy,
            request.Lines.Select(l => (l.ProductId, l.ProductName, l.MovementType, l.Quantity, l.Note)),
            request.NotifyApprovers, submitterUserId);
        _db.StockAdjustmentBatches.Add(batch);
        await _db.SaveChangesAsync(ct);
        return batch.Id;
    }

    private static StockAdjustmentBatchDto ToDto(StockAdjustmentBatch b)
        => new(b.Id, b.BatchRef, b.Status, b.SubmittedBy, b.SubmittedByUserId, b.ApprovedBy, b.RejectionReason,
            b.GetDesignatedApprovers(), b.SubmittedAt, b.ReviewedAt,
            b.Lines.Select(l => new StockAdjustmentBatchLineDto(l.ProductId, l.ProductName, l.MovementType, l.Quantity, l.Note)).ToList());

    public async Task<IReadOnlyList<StockAdjustmentBatchDto>> GetAdjustmentBatches(CancellationToken ct)
    {
        var batches = await _db.StockAdjustmentBatches.AsNoTracking()
            .Include(b => b.Lines)
            .OrderByDescending(b => b.SubmittedAt).ToListAsync(ct);
        return batches.Select(ToDto).ToList();
    }

    public async Task<StockAdjustmentBatchDto?> GetAdjustmentBatchById(Guid id, CancellationToken ct)
    {
        var b = await _db.StockAdjustmentBatches.AsNoTracking()
            .Include(b => b.Lines).FirstOrDefaultAsync(b => b.Id == id, ct);
        return b is null ? null : ToDto(b);
    }

    public async Task ApproveAdjustmentBatch(Guid id, string approvedBy, CancellationToken ct)
    {
        var batch = await _db.StockAdjustmentBatches.Include(b => b.Lines)
            .FirstOrDefaultAsync(b => b.Id == id, ct) ?? throw new InvalidOperationException("Batch not found.");
        if (batch.Status != "PendingApproval") throw new InvalidOperationException("Batch is not pending approval.");
        batch.Approve(approvedBy);
        foreach (var line in batch.Lines)
            await AdjustStock(line.ProductId, new AdjustStockRequest(line.MovementType, line.Quantity, line.Note ?? $"Batch {batch.BatchRef}"), ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task RejectAdjustmentBatch(Guid id, string reason, CancellationToken ct)
    {
        var batch = await _db.StockAdjustmentBatches.FindAsync([id], ct) ?? throw new InvalidOperationException("Batch not found.");
        if (batch.Status != "PendingApproval") throw new InvalidOperationException("Batch is not pending approval.");
        batch.Reject(reason);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<string[]> ReassignApprovers(Guid id, string[] approvers, CancellationToken ct)
    {
        var batch = await _db.StockAdjustmentBatches.FindAsync([id], ct) ?? throw new InvalidOperationException("Batch not found.");
        if (batch.Status != "PendingApproval") throw new InvalidOperationException("Cannot reassign a reviewed batch.");
        batch.ReassignApprovers(approvers);
        await _db.SaveChangesAsync(ct);
        return batch.GetDesignatedApprovers();
    }

    public async Task<Dictionary<Guid, string>> GetBatchStatuses(Guid[] ids, CancellationToken ct)
        => await _db.StockAdjustmentBatches
            .Where(b => ids.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Status, ct);

    // Stock transfers
    public async Task<IReadOnlyList<StockTransferDto>> GetTransfers(CancellationToken ct)
    {
        var rows = await _db.StockTransfers.AsNoTracking()
            .Include(t => t.Lines)
            .OrderByDescending(t => t.CreatedAt).ToListAsync(ct);
        return rows.Select(t => new StockTransferDto(
            t.Id, t.ProductId, t.ProductName, t.FromLocation, t.ToLocation, t.Qty,
            t.Status, t.TransferDate, t.Notes,
            t.Lines.Count > 0
                ? t.Lines.Select(l => new StockTransferLineDto(l.ProductId, l.ProductName, l.Qty)).ToList()
                : null
        )).ToList();
    }

    public async Task<Guid> CreateTransfer(Guid tenantId, CreateStockTransferRequest request, CancellationToken ct)
    {
        StockTransfer transfer;
        if (request.Lines is { Count: > 0 })
        {
            transfer = StockTransfer.CreateWithLines(tenantId, request.FromLocation, request.ToLocation,
                request.Notes, request.Lines.Select(l => (l.ProductId, l.ProductName, l.Qty)));
        }
        else
        {
            transfer = StockTransfer.Create(tenantId, request.ProductId, request.ProductName,
                request.FromLocation, request.ToLocation, request.Qty, request.Notes);
        }
        _db.StockTransfers.Add(transfer);
        await _db.SaveChangesAsync(ct);
        return transfer.Id;
    }

    public async Task CompleteTransfer(Guid id, CancellationToken ct)
    {
        var t = await _db.StockTransfers.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Transfer not found.");
        t.Complete();
        var items = t.Lines.Count > 0
            ? t.Lines.Select(l => (l.ProductId, l.Qty)).ToList()
            : [(t.ProductId, t.Qty)];
        foreach (var (productId, qty) in items)
        {
            await AdjustStock(productId, new AdjustStockRequest("Out", qty, $"Transfer to {t.ToLocation}"), ct);
            await AdjustStock(productId, new AdjustStockRequest("In", qty, $"Transfer from {t.FromLocation}"), ct);
        }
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

    // Warehouses
    public async Task<IReadOnlyList<WarehouseDto>> GetWarehouses(CancellationToken ct)
    {
        var rows = await _db.Warehouses.AsNoTracking().OrderBy(w => w.Name).ToListAsync(ct);
        return rows.Select(w => new WarehouseDto(w.Id, w.Code, w.Name, w.Description, w.IsActive, w.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateWarehouse(Guid tenantId, CreateWarehouseRequest request, CancellationToken ct)
    {
        var w = Warehouse.Create(tenantId, request.Code, request.Name, request.Description);
        _db.Warehouses.Add(w);
        await _db.SaveChangesAsync(ct);
        return w.Id;
    }

    public async Task UpdateWarehouse(Guid id, UpdateWarehouseRequest request, CancellationToken ct)
    {
        var w = await _db.Warehouses.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Warehouse not found.");
        w.Update(request.Code, request.Name, request.Description, request.IsActive);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteWarehouse(Guid id, CancellationToken ct)
    {
        var w = await _db.Warehouses.FindAsync([id], ct);
        if (w is null) return;
        _db.Warehouses.Remove(w);
        await _db.SaveChangesAsync(ct);
    }

    // Stock valuation (weighted average cost)
    public async Task<IReadOnlyList<StockValuationLineDto>> GetStockValuation(CancellationToken ct)
    {
        var products = await _db.Products.AsNoTracking()
            .Where(p => p.CurrentStock > 0)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

        var result = new List<StockValuationLineDto>();
        foreach (var p in products)
        {
            var inMovements = await _db.StockMovements.AsNoTracking()
                .Where(m => m.ProductId == p.Id && m.MovementType == "In")
                .ToListAsync(ct);

            decimal totalCost = inMovements.Sum(m => m.Quantity * p.UnitPrice);
            int totalQty = inMovements.Sum(m => m.Quantity);
            decimal avgCost = totalQty > 0 ? totalCost / totalQty : p.UnitPrice;
            decimal totalValue = p.CurrentStock * avgCost;

            result.Add(new StockValuationLineDto(p.Id, p.Name, p.Sku, p.CurrentStock, Math.Round(avgCost, 4), Math.Round(totalValue, 4)));
        }
        return result;
    }

    // Serial / lot tracking
    public async Task<IReadOnlyList<StockLotDto>> GetStockLots(Guid productId, CancellationToken ct)
    {
        var rows = await _db.StockLots.AsNoTracking()
            .Where(l => l.ProductId == productId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(ct);
        return rows.Select(l => new StockLotDto(l.Id, l.ProductId, l.ProductName, l.LotNumber, l.SerialNumber, l.Qty, l.RemainingQty, l.ExpiryDate, l.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateStockLot(Guid tenantId, CreateStockLotRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([request.ProductId], ct)
            ?? throw new InvalidOperationException("Product not found.");
        var lot = StockLot.Create(tenantId, request.ProductId, product.Name, request.LotNumber, request.SerialNumber, request.Qty, request.ExpiryDate);
        _db.StockLots.Add(lot);
        await _db.SaveChangesAsync(ct);
        return lot.Id;
    }

    public async Task ConsumeStockLot(Guid id, int qty, CancellationToken ct)
    {
        var lot = await _db.StockLots.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Stock lot not found.");
        lot.Consume(qty);
        await _db.SaveChangesAsync(ct);
    }

    // Product variants
    public async Task<IReadOnlyList<ProductVariantGroupDto>> GetVariantGroups(CancellationToken ct)
    {
        var groups = await _db.ProductVariantGroups.AsNoTracking()
            .Include(g => g.Variants)
            .OrderBy(g => g.ProductName)
            .ToListAsync(ct);
        return groups.Select(ToVariantGroupDto).ToList();
    }

    public async Task<ProductVariantGroupDto?> GetVariantGroupByProduct(Guid productId, CancellationToken ct)
    {
        var g = await _db.ProductVariantGroups.AsNoTracking()
            .Include(g => g.Variants)
            .FirstOrDefaultAsync(g => g.ProductId == productId, ct);
        return g is null ? null : ToVariantGroupDto(g);
    }

    public async Task<Guid> CreateVariantGroup(Guid tenantId, CreateVariantGroupRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([request.ProductId], ct)
            ?? throw new InvalidOperationException("Product not found.");
        var group = ProductVariantGroup.Create(tenantId, request.ProductId, product.Name, request.AttributeNames);
        _db.ProductVariantGroups.Add(group);
        await _db.SaveChangesAsync(ct);
        return group.Id;
    }

    public async Task UpdateVariantGroupAttributes(Guid groupId, string[] attributeNames, CancellationToken ct)
    {
        var group = await _db.ProductVariantGroups.FindAsync([groupId], ct)
            ?? throw new InvalidOperationException("Variant group not found.");
        group.UpdateAttributeNames(attributeNames);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteVariantGroup(Guid groupId, CancellationToken ct)
    {
        var group = await _db.ProductVariantGroups.FindAsync([groupId], ct);
        if (group is null) return;
        _db.ProductVariantGroups.Remove(group);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Guid> AddVariant(Guid tenantId, Guid groupId, CreateProductVariantRequest request, CancellationToken ct)
    {
        var group = await _db.ProductVariantGroups.FindAsync([groupId], ct)
            ?? throw new InvalidOperationException("Variant group not found.");
        var variant = ProductVariant.Create(tenantId, groupId, group.ProductId, request.Sku, request.AttributeValues, request.UnitPrice);
        _db.ProductVariants.Add(variant);
        await _db.SaveChangesAsync(ct);
        return variant.Id;
    }

    public async Task UpdateVariant(Guid variantId, UpdateProductVariantRequest request, CancellationToken ct)
    {
        var variant = await _db.ProductVariants.FindAsync([variantId], ct)
            ?? throw new InvalidOperationException("Variant not found.");
        variant.Update(request.Sku, request.UnitPrice, request.IsActive);
        if (request.AttributeValues is { Count: > 0 })
            variant.UpdateAttributeValues(request.AttributeValues);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteVariant(Guid variantId, CancellationToken ct)
    {
        var variant = await _db.ProductVariants.FindAsync([variantId], ct);
        if (variant is null) return;
        _db.ProductVariants.Remove(variant);
        await _db.SaveChangesAsync(ct);
    }

    public async Task AdjustVariantStock(Guid variantId, AdjustStockRequest request, CancellationToken ct)
    {
        var variant = await _db.ProductVariants.FindAsync([variantId], ct)
            ?? throw new InvalidOperationException("Variant not found.");
        var delta = request.MovementType is "Out" or "Sale" ? -Math.Abs(request.Quantity) : Math.Abs(request.Quantity);
        variant.AdjustStock(delta);
        await _db.SaveChangesAsync(ct);
    }

    private static ProductVariantGroupDto ToVariantGroupDto(ProductVariantGroup g)
        => new(g.Id, g.ProductId, g.ProductName, g.GetAttributeNames(), g.CreatedAt,
            g.Variants.Select(v => new ProductVariantDto(
                v.Id, v.GroupId, v.ProductId, v.Sku,
                v.GetAttributeValues(), v.UnitPrice, v.CurrentStock, v.IsActive, v.CreatedAt
            )).ToList()
        );

    // ── Bin Locations ──────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<BinLocationDto>> GetBinLocations(Guid warehouseId, CancellationToken ct)
    {
        var rows = await _db.BinLocations.AsNoTracking()
            .Where(b => b.WarehouseId == warehouseId)
            .OrderBy(b => b.Code)
            .ToListAsync(ct);
        return rows.Select(b => new BinLocationDto(b.Id, b.WarehouseId, b.Code, b.Name, b.Description, b.IsActive, b.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateBinLocation(Guid tenantId, CreateBinLocationRequest request, CancellationToken ct)
    {
        var bin = BinLocation.Create(tenantId, request.WarehouseId, request.Code, request.Name, request.Description);
        _db.BinLocations.Add(bin);
        await _db.SaveChangesAsync(ct);
        return bin.Id;
    }

    public async Task UpdateBinLocation(Guid id, UpdateBinLocationRequest request, CancellationToken ct)
    {
        var bin = await _db.BinLocations.FindAsync([id], ct) ?? throw new InvalidOperationException("Bin location not found.");
        bin.Update(request.Code, request.Name, request.Description);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteBinLocation(Guid id, CancellationToken ct)
    {
        var bin = await _db.BinLocations.FindAsync([id], ct);
        if (bin is null) return;
        _db.BinLocations.Remove(bin);
        await _db.SaveChangesAsync(ct);
    }

    // ── Product Kitting ────────────────────────────────────────────────────────

    public async Task<ProductKitDto?> GetKitLines(Guid kitProductId, CancellationToken ct)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == kitProductId, ct);
        if (product is null) return null;
        var lines = await _db.ProductKitLines.AsNoTracking()
            .Where(l => l.KitProductId == kitProductId)
            .OrderBy(l => l.ComponentProductName)
            .ToListAsync(ct);
        return new ProductKitDto(kitProductId, product.Name,
            lines.Select(l => new ProductKitLineDto(l.Id, l.ComponentProductId, l.ComponentProductName, l.ComponentSku, l.Qty)).ToList());
    }

    public async Task SetKitLines(Guid tenantId, Guid kitProductId, SetKitLinesRequest request, CancellationToken ct)
    {
        var existing = await _db.ProductKitLines.Where(l => l.KitProductId == kitProductId).ToListAsync(ct);
        _db.ProductKitLines.RemoveRange(existing);

        var productIds = request.Lines.Select(l => l.ComponentProductId).ToList();
        var products = await _db.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var item in request.Lines.Where(l => l.Qty > 0))
        {
            if (!products.TryGetValue(item.ComponentProductId, out var comp)) continue;
            _db.ProductKitLines.Add(ProductKitLine.Create(tenantId, kitProductId, item.ComponentProductId, comp.Name, comp.Sku, item.Qty));
        }
        await _db.SaveChangesAsync(ct);
    }

    // ── Stock Aging Report ────────────────────────────────────────────────────

    public async Task<IReadOnlyList<StockAgingLineDto>> GetStockAgingReport(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var products = await _db.Products.AsNoTracking().Where(p => p.IsActive && p.CurrentStock > 0).ToListAsync(ct);
        var productIds = products.Select(p => p.Id).ToList();

        var lastMovements = await _db.StockMovements.AsNoTracking()
            .Where(m => productIds.Contains(m.ProductId))
            .GroupBy(m => m.ProductId)
            .Select(g => new { ProductId = g.Key, LastDate = g.Max(m => m.OccurredAt) })
            .ToListAsync(ct);

        var lastMovementMap = lastMovements.ToDictionary(m => m.ProductId, m => m.LastDate);

        return products.Select(p =>
        {
            var hasMovement = lastMovementMap.TryGetValue(p.Id, out var lastDate);
            var days = hasMovement ? (int)(now - lastDate).TotalDays : 999;
            var bucket = days <= 30 ? "0-30 days"
                : days <= 60 ? "31-60 days"
                : days <= 90 ? "61-90 days"
                : "90+ days";
            return new StockAgingLineDto(p.Id, p.Name, p.Sku, p.Category, p.CurrentStock, p.UnitPrice,
                p.CurrentStock * p.UnitPrice, lastDate, days, bucket);
        }).OrderByDescending(x => x.DaysSinceMovement).ToList();
    }
}
