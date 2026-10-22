using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Pos.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Pos.Infrastructure.Persistence;

public class PosDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public PosDbContext(DbContextOptions<PosDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<PosSale> Sales => Set<PosSale>();
    public DbSet<PosSaleLine> SaleLines => Set<PosSaleLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("pos");

        modelBuilder.Entity<PosSale>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.ReceiptNumber).HasMaxLength(20).IsRequired();
            e.Property(s => s.CustomerName).HasMaxLength(200);
            e.Property(s => s.CustomerPhone).HasMaxLength(20);
            e.Property(s => s.CustomerAddress).HasMaxLength(500);
            e.Property(s => s.SubTotal).HasColumnType("decimal(18,4)");
            e.Property(s => s.DiscountAmount).HasColumnType("decimal(18,4)");
            e.Property(s => s.TaxAmount).HasColumnType("decimal(18,4)");
            e.Property(s => s.TotalAmount).HasColumnType("decimal(18,4)");
            e.Property(s => s.PaymentMethod).HasMaxLength(20).IsRequired();
            e.Property(s => s.Status).HasMaxLength(20).IsRequired();
            e.Property(s => s.Notes).HasMaxLength(500);
            e.Property(s => s.PointsUsed).HasDefaultValue(0);
            e.HasMany(s => s.Lines).WithOne().HasForeignKey(l => l.SaleId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => new { s.TenantId, s.ReceiptNumber }).IsUnique();
            e.HasIndex(s => new { s.TenantId, s.SaleDate });
            e.HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PosSaleLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductCode).HasMaxLength(50).IsRequired();
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.Property(l => l.DiscountPct).HasColumnType("decimal(5,2)");
            e.Property(l => l.LineTotal).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.SaleId);
            e.HasIndex(l => l.TenantId);
            e.HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        });
    }
}
