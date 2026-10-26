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
    }
}
