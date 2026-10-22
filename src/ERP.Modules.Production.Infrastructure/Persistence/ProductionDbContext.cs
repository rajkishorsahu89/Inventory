using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Production.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Production.Infrastructure.Persistence;

public class ProductionDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public ProductionDbContext(DbContextOptions<ProductionDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<BillOfMaterials> Boms => Set<BillOfMaterials>();
    public DbSet<BomLine> BomLines => Set<BomLine>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<WorkOrderLine> WorkOrderLines => Set<WorkOrderLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("production");

        modelBuilder.Entity<BillOfMaterials>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.BomNumber).HasMaxLength(50).IsRequired();
            e.Property(b => b.ProductName).HasMaxLength(200).IsRequired();
            e.Property(b => b.OutputQty).HasColumnType("decimal(18,4)");
            e.Property(b => b.Unit).HasMaxLength(20).IsRequired();
            e.HasMany(b => b.Lines).WithOne().HasForeignKey(l => l.BomId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(b => b.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<BomLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ComponentName).HasMaxLength(200).IsRequired();
            e.Property(l => l.Qty).HasColumnType("decimal(18,4)");
            e.Property(l => l.Unit).HasMaxLength(20).IsRequired();
            e.Property(l => l.Notes).HasMaxLength(500);
            e.HasIndex(l => l.BomId);
        });

        modelBuilder.Entity<WorkOrder>(e =>
        {
            e.HasKey(w => w.Id);
            e.Property(w => w.WoNumber).HasMaxLength(50).IsRequired();
            e.Property(w => w.BomNumber).HasMaxLength(50).IsRequired();
            e.Property(w => w.ProductName).HasMaxLength(200).IsRequired();
            e.Property(w => w.PlannedQty).HasColumnType("decimal(18,4)");
            e.Property(w => w.ActualQty).HasColumnType("decimal(18,4)");
            e.Property(w => w.Status).HasMaxLength(20).IsRequired();
            e.Property(w => w.Priority).HasMaxLength(20).IsRequired().HasDefaultValue("Normal");
            e.Property(w => w.Notes).HasMaxLength(1000);
            e.Property(w => w.LabourCost).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
            e.Property(w => w.MaterialCost).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
            e.HasMany(w => w.Lines).WithOne().HasForeignKey(l => l.WorkOrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(w => w.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<WorkOrderLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ComponentName).HasMaxLength(200).IsRequired();
            e.Property(l => l.RequiredQty).HasColumnType("decimal(18,4)");
            e.Property(l => l.IssuedQty).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.WorkOrderId);
        });
    }
}
