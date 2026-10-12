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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("inventory");

        modelBuilder.Entity<Product>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.Sku).HasMaxLength(50).IsRequired();
            e.Property(p => p.Category).HasMaxLength(100);
            e.Property(p => p.Description).HasMaxLength(1000);
            e.Property(p => p.UnitPrice).HasColumnType("decimal(18,4)");
            e.Property(p => p.Unit).HasMaxLength(20);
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
    }
}
