using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Inventory.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence;

public class InventoryDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public InventoryDbContext(DbContextOptions<InventoryDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferLine> StockTransferLines => Set<StockTransferLine>();
    public DbSet<StockAdjustmentBatch> StockAdjustmentBatches => Set<StockAdjustmentBatch>();
    public DbSet<StockAdjustmentBatchLine> StockAdjustmentBatchLines => Set<StockAdjustmentBatchLine>();
    public DbSet<SupplierProduct> SupplierProducts => Set<SupplierProduct>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StockLot> StockLots => Set<StockLot>();
    public DbSet<ProductVariantGroup> ProductVariantGroups => Set<ProductVariantGroup>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<BinLocation> BinLocations => Set<BinLocation>();
    public DbSet<ProductKitLine> ProductKitLines => Set<ProductKitLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("inventory");

        modelBuilder.Entity<Product>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.Sku).HasMaxLength(50).IsRequired();
            e.Property(p => p.Category).HasMaxLength(100);
            e.Property(p => p.Description).HasMaxLength(2000);
            e.Property(p => p.UnitPrice).HasColumnType("decimal(18,4)");
            e.Property(p => p.Unit).HasMaxLength(20);
            e.Property(p => p.HsnCode).HasMaxLength(20);
            e.Property(p => p.TaxRatePercent).HasColumnType("decimal(5,2)").HasDefaultValue(0m);
            e.Property(p => p.Barcode).HasMaxLength(100);
            e.Property(p => p.Location).HasMaxLength(100);
            e.Property(p => p.ImageUrl).HasMaxLength(500);
            e.HasIndex(p => new { p.TenantId, p.Sku }).IsUnique();
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<StockMovement>(e =>
        {
            e.HasKey(m => m.Id);
            e.Property(m => m.MovementType).HasMaxLength(16).IsRequired();
            e.Property(m => m.Reference).HasMaxLength(100);
            e.Property(m => m.Warehouse).HasMaxLength(100);
            e.Property(m => m.CreatedBy).HasMaxLength(200);
            e.Property(m => m.Note).HasMaxLength(500);
            e.HasIndex(m => m.ProductId);
            e.HasIndex(m => m.TenantId);
            e.HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ProductCategory>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(100).IsRequired();
            e.Property(c => c.Description).HasMaxLength(500);
            e.Property(c => c.Color).HasMaxLength(20);
            e.HasIndex(c => new { c.TenantId, c.Name }).IsUnique();
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<StockTransfer>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.ProductName).HasMaxLength(200).IsRequired();
            e.Property(t => t.FromLocation).HasMaxLength(200).IsRequired();
            e.Property(t => t.ToLocation).HasMaxLength(200).IsRequired();
            e.Property(t => t.Status).HasMaxLength(20).IsRequired();
            e.Property(t => t.Notes).HasMaxLength(500);
            e.HasIndex(t => t.ProductId);
            e.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
            e.HasMany(t => t.Lines).WithOne().HasForeignKey(l => l.TransferId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StockTransferLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.HasIndex(l => l.TransferId);
        });

        modelBuilder.Entity<StockAdjustmentBatch>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.BatchRef).HasMaxLength(50).IsRequired();
            e.Property(b => b.Status).HasMaxLength(30).IsRequired();
            e.Property(b => b.SubmittedBy).HasMaxLength(200).IsRequired();
            e.Property(b => b.SubmittedByUserId);
            e.Property(b => b.ApprovedBy).HasMaxLength(200);
            e.Property(b => b.RejectionReason).HasMaxLength(500);
            e.Property(b => b.DesignatedApproversJson).HasMaxLength(1000);
            e.HasQueryFilter(b => b.TenantId == _tenantContext.TenantId);
            e.HasMany(b => b.Lines).WithOne().HasForeignKey(l => l.BatchId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StockAdjustmentBatchLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.MovementType).HasMaxLength(20).IsRequired();
            e.Property(l => l.Note).HasMaxLength(500);
            e.HasIndex(l => l.BatchId);
        });

        modelBuilder.Entity<SupplierProduct>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.SupplierName).HasMaxLength(200).IsRequired();
            e.Property(s => s.ProductName).HasMaxLength(200).IsRequired();
            e.Property(s => s.Sku).HasMaxLength(50).IsRequired();
            e.Property(s => s.SupplierSku).HasMaxLength(100);
            e.Property(s => s.UnitPrice).HasColumnType("decimal(18,4)");
            e.HasIndex(s => s.ProductId);
            e.HasIndex(s => s.SupplierId);
            e.HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ProductImage>(e =>
        {
            e.ToTable("ProductImages");
            e.HasKey(i => i.Id);
            e.Property(i => i.Url).HasMaxLength(500).IsRequired();
            e.HasIndex(i => i.ProductId);
        });

        modelBuilder.Entity<Warehouse>(e =>
        {
            e.HasKey(w => w.Id);
            e.Property(w => w.Code).HasMaxLength(20).IsRequired();
            e.Property(w => w.Name).HasMaxLength(200).IsRequired();
            e.Property(w => w.Description).HasMaxLength(500);
            e.HasIndex(w => new { w.TenantId, w.Code }).IsUnique();
            e.HasQueryFilter(w => w.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<StockLot>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.LotNumber).HasMaxLength(100).IsRequired();
            e.Property(l => l.SerialNumber).HasMaxLength(100);
            e.HasIndex(l => l.ProductId);
            e.HasIndex(l => new { l.TenantId, l.LotNumber });
            e.HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ProductVariantGroup>(e =>
        {
            e.HasKey(g => g.Id);
            e.Property(g => g.ProductName).HasMaxLength(200).IsRequired();
            e.Property(g => g.AttributeNamesJson).HasMaxLength(500).IsRequired();
            e.HasIndex(g => g.ProductId).IsUnique();
            e.HasQueryFilter(g => g.TenantId == _tenantContext.TenantId);
            e.HasMany(g => g.Variants).WithOne().HasForeignKey(v => v.GroupId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProductVariant>(e =>
        {
            e.HasKey(v => v.Id);
            e.Property(v => v.Sku).HasMaxLength(100).IsRequired();
            e.Property(v => v.AttributeValuesJson).HasMaxLength(1000).IsRequired();
            e.Property(v => v.UnitPrice).HasColumnType("decimal(18,4)");
            e.HasIndex(v => new { v.TenantId, v.Sku }).IsUnique();
            e.HasIndex(v => v.GroupId);
            e.HasQueryFilter(v => v.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<Product>(e =>
        {
            e.Property(p => p.CostingMethod).HasMaxLength(10).HasDefaultValue("Average");
            e.Property(p => p.IsKit).HasDefaultValue(false);
        });

        modelBuilder.Entity<BinLocation>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.Code).HasMaxLength(20).IsRequired();
            e.Property(b => b.Name).HasMaxLength(100).IsRequired();
            e.Property(b => b.Description).HasMaxLength(500);
            e.HasIndex(b => new { b.TenantId, b.WarehouseId, b.Code }).IsUnique();
            e.HasQueryFilter(b => b.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ProductKitLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ComponentProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.ComponentSku).HasMaxLength(50).IsRequired();
            e.HasIndex(l => l.KitProductId);
            e.HasIndex(l => new { l.KitProductId, l.ComponentProductId }).IsUnique();
            e.HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        });
    }
}
