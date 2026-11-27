using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Workflows.Infrastructure.Persistence;

public class WorkflowDefinition : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public string Name { get; set; } = null!;
    public string EntityType { get; set; } = null!;
    public string TriggerCondition { get; set; } = "Always";
    public decimal? TriggerValue { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public List<WorkflowStep> Steps { get; set; } = new();
}

public class WorkflowStep : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid DefinitionId { get; set; }
    public int StepOrder { get; set; }
    public string StepName { get; set; } = null!;
    public string ApproverType { get; set; } = "User";
    public string ApproverId { get; set; } = null!;
    public int DaysToRespond { get; set; } = 3;
    public bool IsParallel { get; set; } = false;
    public string? EscalateTo { get; set; }
    public string? StepCondition { get; set; }
    public decimal? StepConditionValue { get; set; }
}

public class WorkflowInstance : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid DefinitionId { get; set; }
    public string EntityType { get; set; } = null!;
    public Guid EntityId { get; set; }
    public string Status { get; set; } = "Pending";
    public int CurrentStepOrder { get; set; } = 1;
    public DateTime CreatedAt { get; set; }
    public Guid? SubmittedByUserId { get; set; }
    public DateTime? StepStartedAt { get; set; }
    public string? EntityRef { get; set; }
    public decimal? TriggerAmount { get; set; }
    public List<WorkflowDecision> Decisions { get; set; } = new();
}

public class WorkflowDelegation : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public string DelegatorEmail { get; set; } = null!;
    public string DelegateEmail { get; set; } = null!;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class WorkflowDecision : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid InstanceId { get; set; }
    public int StepOrder { get; set; }
    public string Decision { get; set; } = null!;
    public string ActorId { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTime DecidedAt { get; set; }
}

public class WorkflowsDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public WorkflowsDbContext(DbContextOptions<WorkflowsDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<WorkflowDefinition> Definitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowStep> Steps => Set<WorkflowStep>();
    public DbSet<WorkflowInstance> Instances => Set<WorkflowInstance>();
    public DbSet<WorkflowDecision> Decisions => Set<WorkflowDecision>();
    public DbSet<WorkflowDelegation> Delegations => Set<WorkflowDelegation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("workflows");

        modelBuilder.Entity<WorkflowDefinition>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.Name).HasMaxLength(200).IsRequired();
            e.Property(d => d.EntityType).HasMaxLength(50).IsRequired();
            e.Property(d => d.TriggerCondition).HasMaxLength(20).IsRequired();
            e.Property(d => d.TriggerValue).HasColumnType("decimal(18,2)");
            e.HasMany(d => d.Steps).WithOne().HasForeignKey(s => s.DefinitionId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
            e.Ignore(d => d.DomainEvents);
        });

        modelBuilder.Entity<WorkflowStep>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.StepName).HasMaxLength(200).IsRequired();
            e.Property(s => s.ApproverType).HasMaxLength(20).IsRequired();
            e.Property(s => s.ApproverId).HasMaxLength(200).IsRequired();
            e.Property(s => s.EscalateTo).HasMaxLength(200);
            e.Property(s => s.StepCondition).HasMaxLength(20);
            e.Property(s => s.StepConditionValue).HasColumnType("decimal(18,2)");
            e.HasIndex(s => s.DefinitionId);
            e.Ignore(s => s.DomainEvents);
        });

        modelBuilder.Entity<WorkflowInstance>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.EntityType).HasMaxLength(50).IsRequired();
            e.Property(i => i.Status).HasMaxLength(20).IsRequired();
            e.Property(i => i.SubmittedByUserId);
            e.Property(i => i.StepStartedAt);
            e.Property(i => i.EntityRef).HasMaxLength(50);
            e.Property(i => i.TriggerAmount).HasColumnType("decimal(18,2)");
            e.HasMany(i => i.Decisions).WithOne().HasForeignKey(d => d.InstanceId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(i => i.TenantId == _tenantContext.TenantId);
            e.Ignore(i => i.DomainEvents);
        });

        modelBuilder.Entity<WorkflowDecision>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.Decision).HasMaxLength(20).IsRequired();
            e.Property(d => d.ActorId).HasMaxLength(200).IsRequired();
            e.Property(d => d.Notes).HasMaxLength(1000);
            e.HasIndex(d => d.InstanceId);
            e.Ignore(d => d.DomainEvents);
        });

        modelBuilder.Entity<WorkflowDelegation>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.DelegatorEmail).HasMaxLength(200).IsRequired();
            e.Property(d => d.DelegateEmail).HasMaxLength(200).IsRequired();
            e.Property(d => d.Reason).HasMaxLength(500);
            e.HasIndex(d => new { d.TenantId, d.DelegateEmail });
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
            e.Ignore(d => d.DomainEvents);
        });
    }
}
