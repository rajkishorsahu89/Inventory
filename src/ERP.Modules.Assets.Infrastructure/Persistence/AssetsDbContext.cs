using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Assets.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Assets.Infrastructure.Persistence;

public class AssetsDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public AssetsDbContext(DbContextOptions<AssetsDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<AssetDepreciation> AssetDepreciations => Set<AssetDepreciation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("assets");

        modelBuilder.Entity<Asset>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.AssetCode).HasMaxLength(50).IsRequired();
            e.Property(a => a.Name).HasMaxLength(200).IsRequired();
            e.Property(a => a.Category).HasMaxLength(100);
            e.Property(a => a.PurchaseCost).HasColumnType("decimal(18,4)");
            e.Property(a => a.CurrentValue).HasColumnType("decimal(18,4)");
            e.Property(a => a.DepreciationMethod).HasMaxLength(20).IsRequired();
            e.Property(a => a.Location).HasMaxLength(200);
            e.Property(a => a.AssignedTo).HasMaxLength(200);
            e.Property(a => a.Status).HasMaxLength(20).IsRequired();
            e.Property(a => a.Notes).HasMaxLength(1000);
            e.HasIndex(a => new { a.TenantId, a.AssetCode }).IsUnique();
            e.HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AssetDepreciation>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.Amount).HasColumnType("decimal(18,4)");
            e.Property(d => d.ClosingValue).HasColumnType("decimal(18,4)");
            e.Property(d => d.Notes).HasMaxLength(500);
            e.HasIndex(d => d.AssetId);
            e.HasIndex(d => d.TenantId);
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        });
    }
}
