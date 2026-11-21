using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Contracts.Infrastructure.Persistence;

public class Contract : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public string ContractNumber { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string PartyType { get; set; } = null!;
    public Guid? PartyId { get; set; }
    public string PartyName { get; set; } = null!;
    public string ContractType { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal Value { get; set; }
    public string Status { get; set; } = "Draft";
    public int RenewalAlertDays { get; set; } = 30;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? RenewedFromId { get; set; }
    public string? SignatureType { get; set; }
    public string? SignatureName { get; set; }
    public string? SignatureData { get; set; }
    public DateTime? SignedAt { get; set; }
    public string? PartySignatureType { get; set; }
    public string? PartySignatureName { get; set; }
    public string? PartySignatureData { get; set; }
    public DateTime? PartySignedAt { get; set; }
    // True when the user has uploaded their own PDF; system PDF is used as fallback.
    public bool HasCustomPdf { get; set; }
    public List<ContractLine> Lines { get; set; } = new();
}

public class ContractHistory
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ContractId { get; set; }
    public string EventType { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string? Actor { get; set; }
    public DateTime OccurredAt { get; set; }
}

public class ContractSigningToken
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ContractId { get; set; }
    public string Token { get; set; } = null!;
    public string OrgName { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}

public class ContractLine : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid ContractId { get; set; }
    public string Description { get; set; } = null!;
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount => Qty * UnitPrice;
}

public class ContractTemplate
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string ContractType { get; set; } = "Service";
    public string? DefaultNotes { get; set; }
    public int RenewalAlertDays { get; set; } = 30;
    public decimal DefaultValue { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ContractTemplateLine> Lines { get; set; } = new();
}

public class ContractTemplateLine
{
    public Guid Id { get; set; }
    public Guid TemplateId { get; set; }
    public string Description { get; set; } = null!;
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
}

public class ContractApprovalPolicy
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public bool IsEnabled { get; set; }
    public decimal? RequireAboveValue { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ContractApprovalStep> Steps { get; set; } = new();
}

public class ContractApprovalStep
{
    public Guid Id { get; set; }
    public Guid PolicyId { get; set; }
    public int Order { get; set; }
    public string ApproverName { get; set; } = null!;
    public string ApproverEmail { get; set; } = null!;
}

public class ContractApproval
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ContractId { get; set; }
    public string Status { get; set; } = "Pending";
    public string? Notes { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecidedByName { get; set; }
    public string? SignatureType { get; set; }
    public string? SignatureName { get; set; }
    public string? SignatureData { get; set; }
}

public class ContractAmendment
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ContractId { get; set; }
    public int VersionNumber { get; set; }
    public string Description { get; set; } = null!;
    public string ChangeType { get; set; } = "Minor";
    public string? AmendedBy { get; set; }
    public DateTime AmendedAt { get; set; }
}

public class ContractClause
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Title { get; set; } = null!;
    public string Content { get; set; } = null!;
    public string Category { get; set; } = "General";
    public DateTime CreatedAt { get; set; }
}

public class ContractsDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public ContractsDbContext(DbContextOptions<ContractsDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<ContractLine> ContractLines => Set<ContractLine>();
    public DbSet<ContractSigningToken> ContractSigningTokens => Set<ContractSigningToken>();
    public DbSet<ContractTemplate> ContractTemplates => Set<ContractTemplate>();
    public DbSet<ContractTemplateLine> ContractTemplateLines => Set<ContractTemplateLine>();
    public DbSet<ContractApprovalPolicy> ContractApprovalPolicies => Set<ContractApprovalPolicy>();
    public DbSet<ContractApprovalStep> ContractApprovalSteps => Set<ContractApprovalStep>();
    public DbSet<ContractApproval> ContractApprovals => Set<ContractApproval>();
    public DbSet<ContractHistory> ContractHistory => Set<ContractHistory>();
    public DbSet<ContractAmendment> ContractAmendments => Set<ContractAmendment>();
    public DbSet<ContractClause> ContractClauses => Set<ContractClause>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("contracts");

        modelBuilder.Entity<Contract>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.ContractNumber).HasMaxLength(50).IsRequired();
            e.Property(c => c.Title).HasMaxLength(300).IsRequired();
            e.Property(c => c.PartyType).HasMaxLength(20).IsRequired();
            e.Property(c => c.PartyName).HasMaxLength(300).IsRequired();
            e.Property(c => c.ContractType).HasMaxLength(30).IsRequired();
            e.Property(c => c.Value).HasColumnType("decimal(18,2)");
            e.Property(c => c.Status).HasMaxLength(20).IsRequired();
            e.Property(c => c.Notes).HasColumnType("nvarchar(max)");
            e.Property(c => c.SignatureType).HasMaxLength(10);
            e.Property(c => c.SignatureName).HasMaxLength(200);
            e.Property(c => c.SignatureData).HasColumnType("text");
            e.Property(c => c.PartySignatureType).HasMaxLength(20);
            e.Property(c => c.PartySignatureName).HasMaxLength(200);
            e.Property(c => c.PartySignatureData).HasColumnType("text");
            e.Property(c => c.HasCustomPdf).HasDefaultValue(false);
            e.HasMany(c => c.Lines).WithOne().HasForeignKey(l => l.ContractId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
            e.Ignore(c => c.DomainEvents);
        });

        modelBuilder.Entity<ContractHistory>(e =>
        {
            e.HasKey(h => h.Id);
            e.Property(h => h.EventType).HasMaxLength(30).IsRequired();
            e.Property(h => h.Description).HasMaxLength(500).IsRequired();
            e.Property(h => h.Actor).HasMaxLength(200);
            e.HasIndex(h => h.ContractId);
            e.HasIndex(h => new { h.TenantId, h.ContractId });
            e.ToTable("ContractHistory");
        });

        modelBuilder.Entity<ContractSigningToken>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Token).HasMaxLength(64).IsRequired();
            e.Property(t => t.OrgName).HasMaxLength(300);
            e.HasIndex(t => t.Token).IsUnique();
            e.HasIndex(t => t.ContractId);
            e.ToTable("ContractSigningTokens");
        });

        modelBuilder.Entity<ContractLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.Description).HasMaxLength(500).IsRequired();
            e.Property(l => l.Qty).HasColumnType("decimal(18,4)");
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,2)");
            e.Ignore(l => l.Amount);
            e.HasIndex(l => l.ContractId);
            e.Ignore(l => l.DomainEvents);
        });

        modelBuilder.Entity<ContractTemplate>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Name).HasMaxLength(300).IsRequired();
            e.Property(t => t.Description).HasMaxLength(1000);
            e.Property(t => t.ContractType).HasMaxLength(30).IsRequired();
            e.Property(t => t.DefaultNotes).HasColumnType("nvarchar(max)");
            e.Property(t => t.DefaultValue).HasColumnType("decimal(18,2)");
            e.HasMany(t => t.Lines).WithOne().HasForeignKey(l => l.TemplateId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ContractTemplateLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.Description).HasMaxLength(500).IsRequired();
            e.Property(l => l.Qty).HasColumnType("decimal(18,4)");
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,2)");
            e.HasIndex(l => l.TemplateId);
        });

        modelBuilder.Entity<ContractApprovalPolicy>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.RequireAboveValue).HasColumnType("decimal(18,2)");
            e.HasMany(p => p.Steps).WithOne().HasForeignKey(s => s.PolicyId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(p => p.TenantId).IsUnique();
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ContractApprovalStep>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.ApproverName).HasMaxLength(200).IsRequired();
            e.Property(s => s.ApproverEmail).HasMaxLength(200).IsRequired();
            e.HasIndex(s => s.PolicyId);
        });

        modelBuilder.Entity<ContractApproval>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Status).HasMaxLength(20).IsRequired();
            e.Property(a => a.Notes).HasMaxLength(1000);
            e.Property(a => a.DecidedByName).HasMaxLength(200);
            e.Property(a => a.SignatureType).HasMaxLength(10);
            e.Property(a => a.SignatureName).HasMaxLength(200);
            e.Property(a => a.SignatureData).HasColumnType("text");
            e.HasIndex(a => a.ContractId);
            e.HasIndex(a => new { a.TenantId, a.Status });
        });

        modelBuilder.Entity<ContractAmendment>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Description).HasMaxLength(1000).IsRequired();
            e.Property(a => a.ChangeType).HasMaxLength(10).IsRequired();
            e.Property(a => a.AmendedBy).HasMaxLength(200);
            e.HasIndex(a => a.ContractId);
            e.HasIndex(a => new { a.TenantId, a.ContractId });
            e.ToTable("ContractAmendments");
        });

        modelBuilder.Entity<ContractClause>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Title).HasMaxLength(300).IsRequired();
            e.Property(c => c.Content).HasColumnType("nvarchar(max)").IsRequired();
            e.Property(c => c.Category).HasMaxLength(100).IsRequired();
            e.HasIndex(c => c.TenantId);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
            e.ToTable("ContractClauses");
        });
    }
}
