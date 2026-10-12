using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Quality.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Quality.Infrastructure.Persistence;

public class QualityDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public QualityDbContext(DbContextOptions<QualityDbContext> options, ITenantContext tenantContext) : base(options)
        => _tenantContext = tenantContext;

    public DbSet<QualityInspection> Inspections => Set<QualityInspection>();
    public DbSet<QualityInspectionLine> InspectionLines => Set<QualityInspectionLine>();
    public DbSet<CorrectiveAction> CorrectiveActions => Set<CorrectiveAction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("quality");

        modelBuilder.Entity<QualityInspection>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.ReferenceType).HasMaxLength(30).IsRequired();
            e.Property(i => i.InspectorName).HasMaxLength(200).IsRequired();
            e.Property(i => i.Status).HasMaxLength(20).IsRequired();
            e.Property(i => i.Notes).HasMaxLength(1000);
            e.HasMany(i => i.Lines).WithOne().HasForeignKey(l => l.InspectionId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(i => i.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<QualityInspectionLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.Result).HasMaxLength(20).IsRequired();
            e.Property(l => l.Notes).HasMaxLength(500);
            e.HasIndex(l => l.InspectionId);
        });

        modelBuilder.Entity<CorrectiveAction>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Title).HasMaxLength(200).IsRequired();
            e.Property(c => c.Description).HasMaxLength(1000);
            e.Property(c => c.AssignedTo).HasMaxLength(200);
            e.Property(c => c.Status).HasMaxLength(20).IsRequired();
            e.Property(c => c.ClosingNotes).HasMaxLength(1000);
            e.HasIndex(c => c.InspectionId);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        });
    }
}
