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
    public DbSet<SupplierProduct> SupplierProducts => Set<SupplierProduct>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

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
    }
}
