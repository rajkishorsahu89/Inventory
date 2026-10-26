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
    public List<ContractLine> Lines { get; set; } = new();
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
            e.Property(c => c.Notes).HasMaxLength(2000);
            e.HasMany(c => c.Lines).WithOne().HasForeignKey(l => l.ContractId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
            e.Ignore(c => c.DomainEvents);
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
    }
}
