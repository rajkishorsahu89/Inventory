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
    public DbSet<AssetCategory> AssetCategories => Set<AssetCategory>();
    public DbSet<AssetMaintenance> AssetMaintenances => Set<AssetMaintenance>();
    public DbSet<AssetAssignmentHistory> AssetAssignmentHistories => Set<AssetAssignmentHistory>();
    public DbSet<AssetAudit> AssetAudits => Set<AssetAudit>();
    public DbSet<AssetAuditItem> AssetAuditItems => Set<AssetAuditItem>();
    public DbSet<AssetTransferRequest> AssetTransferRequests => Set<AssetTransferRequest>();
    public DbSet<AssetTransferApprovalPolicy> AssetTransferApprovalPolicies => Set<AssetTransferApprovalPolicy>();
    public DbSet<AssetTransferApprovalChainStep> AssetTransferApprovalChainSteps => Set<AssetTransferApprovalChainStep>();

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
            e.Property(a => a.InsurancePolicyNumber).HasMaxLength(100);
            e.Property(a => a.DisposalReason).HasMaxLength(500);
            e.Property(a => a.DisposalProceeds).HasColumnType("decimal(18,4)");
            e.HasIndex(a => new { a.TenantId, a.AssetCode }).IsUnique();
            e.HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AssetMaintenance>(e =>
        {
            e.HasKey(m => m.Id);
            e.Property(m => m.Description).HasMaxLength(500).IsRequired();
            e.Property(m => m.Vendor).HasMaxLength(200);
            e.Property(m => m.Cost).HasColumnType("decimal(18,4)");
            e.Property(m => m.Status).HasMaxLength(20).IsRequired();
            e.Property(m => m.Notes).HasMaxLength(1000);
            e.HasIndex(m => m.AssetId);
            e.HasIndex(m => m.TenantId);
            e.HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AssetAssignmentHistory>(e =>
        {
            e.HasKey(h => h.Id);
            e.Property(h => h.AssignedTo).HasMaxLength(200);
            e.HasIndex(h => h.AssetId);
            e.HasIndex(h => h.TenantId);
            e.HasQueryFilter(h => h.TenantId == _tenantContext.TenantId);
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

        modelBuilder.Entity<AssetCategory>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(100).IsRequired();
            e.Property(c => c.Description).HasMaxLength(500);
            e.HasIndex(c => new { c.TenantId, c.Name }).IsUnique();
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AssetAudit>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Title).HasMaxLength(200).IsRequired();
            e.Property(a => a.Description).HasMaxLength(1000);
            e.Property(a => a.Status).HasMaxLength(20).IsRequired();
            e.Property(a => a.InitiatedBy).HasMaxLength(200).IsRequired();
            e.HasIndex(a => a.TenantId);
            e.HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AssetAuditItem>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.AssetCode).HasMaxLength(50).IsRequired();
            e.Property(i => i.AssetName).HasMaxLength(200).IsRequired();
            e.Property(i => i.Status).HasMaxLength(20).IsRequired();
            e.Property(i => i.VerifiedBy).HasMaxLength(200);
            e.Property(i => i.Condition).HasMaxLength(100);
            e.Property(i => i.Notes).HasMaxLength(1000);
            e.HasIndex(i => i.AuditId);
            e.HasIndex(i => i.TenantId);
            e.HasQueryFilter(i => i.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AssetTransferRequest>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.AssetCode).HasMaxLength(50).IsRequired();
            e.Property(t => t.AssetName).HasMaxLength(200).IsRequired();
            e.Property(t => t.RequestedBy).HasMaxLength(200).IsRequired();
            e.Property(t => t.FromLocation).HasMaxLength(200);
            e.Property(t => t.ToLocation).HasMaxLength(200).IsRequired();
            e.Property(t => t.Reason).HasMaxLength(1000);
            e.Property(t => t.Status).HasMaxLength(20).IsRequired();
            e.Property(t => t.ApprovedBy).HasMaxLength(200);
            e.Property(t => t.RejectedReason).HasMaxLength(1000);
            e.HasIndex(t => t.AssetId);
            e.HasIndex(t => t.TenantId);
            e.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AssetTransferApprovalPolicy>(e =>
        {
            e.ToTable("AssetTransferApprovalPolicies", "assets");
            e.HasKey(x => x.Id);
            e.Property(x => x.RequireAboveValue).HasColumnType("decimal(18,2)");
            e.HasMany(x => x.Steps).WithOne().HasForeignKey(s => s.PolicyId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AssetTransferApprovalChainStep>(e =>
        {
            e.ToTable("AssetTransferApprovalChainSteps", "assets");
            e.HasKey(x => x.Id);
            e.Property(x => x.ApproverName).HasMaxLength(200).IsRequired();
            e.Property(x => x.ApproverEmail).HasMaxLength(300).IsRequired();
            e.HasIndex(x => x.PolicyId);
            e.HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        });
    }
}
