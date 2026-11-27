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
    public DbSet<AqlSamplingPlan> AqlPlans => Set<AqlSamplingPlan>();
    public DbSet<AqlSamplingRow> AqlRows => Set<AqlSamplingRow>();
    public DbSet<InspectionTemplate> Templates => Set<InspectionTemplate>();
    public DbSet<InspectionTemplateLine> TemplateLines => Set<InspectionTemplateLine>();
    public DbSet<NonConformanceReport> Ncrs => Set<NonConformanceReport>();
    public DbSet<QualityDocument> Documents => Set<QualityDocument>();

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
            e.Property(i => i.AqlDecision).HasMaxLength(20);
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

        modelBuilder.Entity<AqlSamplingPlan>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.AqlLevel).HasMaxLength(10).IsRequired();
            e.HasMany(p => p.Rows).WithOne().HasForeignKey(r => r.PlanId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AqlSamplingRow>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasIndex(r => r.PlanId);
        });

        modelBuilder.Entity<InspectionTemplate>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Name).HasMaxLength(200).IsRequired();
            e.Property(t => t.ProductName).HasMaxLength(200);
            e.Property(t => t.SupplierName).HasMaxLength(200);
            e.Property(t => t.Instructions).HasMaxLength(2000);
            e.HasMany(t => t.Lines).WithOne().HasForeignKey(l => l.TemplateId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<InspectionTemplateLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.CheckPoint).HasMaxLength(500).IsRequired();
            e.Property(l => l.Criteria).HasMaxLength(500);
            e.HasIndex(l => l.TemplateId);
        });

        modelBuilder.Entity<NonConformanceReport>(e =>
        {
            e.HasKey(n => n.Id);
            e.Property(n => n.NcrNumber).HasMaxLength(20).IsRequired();
            e.Property(n => n.Source).HasMaxLength(30).IsRequired();
            e.Property(n => n.Title).HasMaxLength(200).IsRequired();
            e.Property(n => n.Description).HasMaxLength(2000);
            e.Property(n => n.ProductName).HasMaxLength(200);
            e.Property(n => n.Disposition).HasMaxLength(30).IsRequired();
            e.Property(n => n.Status).HasMaxLength(20).IsRequired();
            e.Property(n => n.AssignedTo).HasMaxLength(200);
            e.Property(n => n.ClosingNotes).HasMaxLength(1000);
            e.HasQueryFilter(n => n.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<QualityDocument>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.DocNumber).HasMaxLength(30).IsRequired();
            e.Property(d => d.Title).HasMaxLength(200).IsRequired();
            e.Property(d => d.DocType).HasMaxLength(30).IsRequired();
            e.Property(d => d.Revision).HasMaxLength(10).IsRequired();
            e.Property(d => d.Status).HasMaxLength(20).IsRequired();
            e.Property(d => d.ApprovedBy).HasMaxLength(200);
            e.Property(d => d.Content).HasMaxLength(10000);
            e.Property(d => d.FilePath).HasMaxLength(500);
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        });
    }
}
