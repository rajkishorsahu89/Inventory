using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Subscriptions.Infrastructure.Persistence;

public class SubscriptionPlan : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string BillingCycle { get; set; } = null!;
    public decimal Price { get; set; }
    public int TrialDays { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class Subscription : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = null!;
    public string CustomerEmail { get; set; } = null!;
    public Guid PlanId { get; set; }
    public string PlanName { get; set; } = null!;
    public string BillingCycle { get; set; } = null!;
    public decimal Price { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime StartDate { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SubscriptionHistoryEntry : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid SubscriptionId { get; set; }
    public string Event { get; set; } = null!;
    public string? Description { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SubscriptionPayment : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid SubscriptionId { get; set; }
    public decimal Amount { get; set; }
    public string BillingPeriod { get; set; } = null!;
    public DateTime? PaidAt { get; set; }
    public string Status { get; set; } = "Pending";
    public string? Method { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SubscriptionsDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public SubscriptionsDbContext(DbContextOptions<SubscriptionsDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<SubscriptionPlan> Plans => Set<SubscriptionPlan>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<SubscriptionHistoryEntry> History => Set<SubscriptionHistoryEntry>();
    public DbSet<SubscriptionPayment> Payments => Set<SubscriptionPayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("subscriptions");

        modelBuilder.Entity<SubscriptionPlan>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.Description).HasMaxLength(1000);
            e.Property(p => p.BillingCycle).HasMaxLength(20).IsRequired();
            e.Property(p => p.Price).HasColumnType("decimal(18,2)");
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
            e.Ignore(p => p.DomainEvents);
        });

        modelBuilder.Entity<Subscription>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.CustomerName).HasMaxLength(300).IsRequired();
            e.Property(s => s.CustomerEmail).HasMaxLength(300).IsRequired();
            e.Property(s => s.PlanName).HasMaxLength(200).IsRequired();
            e.Property(s => s.BillingCycle).HasMaxLength(20).IsRequired();
            e.Property(s => s.Price).HasColumnType("decimal(18,2)");
            e.Property(s => s.Status).HasMaxLength(20).IsRequired();
            e.HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
            e.Ignore(s => s.DomainEvents);
        });

        modelBuilder.Entity<SubscriptionHistoryEntry>(e =>
        {
            e.HasKey(h => h.Id);
            e.Property(h => h.Event).HasMaxLength(100).IsRequired();
            e.Property(h => h.Description).HasMaxLength(500);
            e.Property(h => h.CreatedBy).HasMaxLength(300);
            e.HasIndex(h => h.SubscriptionId);
            e.HasQueryFilter(h => h.TenantId == _tenantContext.TenantId);
            e.Ignore(h => h.DomainEvents);
        });

        modelBuilder.Entity<SubscriptionPayment>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.BillingPeriod).HasMaxLength(20).IsRequired();
            e.Property(p => p.Status).HasMaxLength(20).IsRequired();
            e.Property(p => p.Method).HasMaxLength(100);
            e.Property(p => p.Notes).HasMaxLength(500);
            e.HasIndex(p => p.SubscriptionId);
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
            e.Ignore(p => p.DomainEvents);
        });
    }
}
