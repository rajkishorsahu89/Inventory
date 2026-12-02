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
    // Upgrade/downgrade tracking
    public Guid? PreviousPlanId { get; set; }
    public string? PreviousPlanName { get; set; }
    public DateTime? PlanChangedAt { get; set; }
    // Self-service portal token
    public string? SelfServiceToken { get; set; }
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
    // Dunning management
    public int FailedAttempts { get; set; }
    public DateTime? NextRetryAt { get; set; }
    public string? DunningStatus { get; set; }
    // Payment gateway
    public string? GatewayPaymentId { get; set; }
    public string? GatewayProvider { get; set; }
}

public class SubscriptionDunningLog : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid PaymentId { get; set; }
    public int AttemptNumber { get; set; }
    public DateTime AttemptedAt { get; set; }
    public string Status { get; set; } = null!;
    public string? ErrorMessage { get; set; }
    public string? GatewayProvider { get; set; }
}

public class SubscriptionRevenueEntry : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid SubscriptionId { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal RecognizedAmount { get; set; }
    public decimal DeferredAmount { get; set; }
    public string Status { get; set; } = "Deferred";
    public DateTime? RecognizedAt { get; set; }
    public DateTime? PostedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SubscriptionSupportTicket : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid SubscriptionId { get; set; }
    public string CustomerName { get; set; } = null!;
    public string CustomerEmail { get; set; } = null!;
    public string Subject { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string Status { get; set; } = "Open";   // Open / InProgress / Resolved / Closed
    public string Priority { get; set; } = "Medium"; // Low / Medium / High
    public string? Resolution { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class SubscriptionTicketComment : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid TicketId { get; set; }
    public string Body { get; set; } = null!;
    public string AuthorName { get; set; } = null!;
    public string AuthorType { get; set; } = "Staff"; // "Staff" | "Customer"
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
    public DbSet<SubscriptionDunningLog> DunningLogs => Set<SubscriptionDunningLog>();
    public DbSet<SubscriptionRevenueEntry> RevenueEntries => Set<SubscriptionRevenueEntry>();
    public DbSet<SubscriptionSupportTicket> SupportTickets => Set<SubscriptionSupportTicket>();
    public DbSet<SubscriptionTicketComment> TicketComments => Set<SubscriptionTicketComment>();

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
            e.Property(s => s.PreviousPlanName).HasMaxLength(200);
            e.Property(s => s.SelfServiceToken).HasMaxLength(100);
            e.HasIndex(s => new { s.TenantId, s.SelfServiceToken }).IsUnique().HasFilter("[SelfServiceToken] IS NOT NULL");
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
            e.Property(p => p.DunningStatus).HasMaxLength(20);
            e.Property(p => p.GatewayPaymentId).HasMaxLength(200);
            e.Property(p => p.GatewayProvider).HasMaxLength(100);
            e.HasIndex(p => p.SubscriptionId);
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
            e.Ignore(p => p.DomainEvents);
        });

        modelBuilder.Entity<SubscriptionDunningLog>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.Status).HasMaxLength(20).IsRequired();
            e.Property(d => d.ErrorMessage).HasMaxLength(500);
            e.Property(d => d.GatewayProvider).HasMaxLength(100);
            e.HasIndex(d => d.PaymentId);
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
            e.Ignore(d => d.DomainEvents);
        });

        modelBuilder.Entity<SubscriptionRevenueEntry>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.TotalAmount).HasColumnType("decimal(18,2)");
            e.Property(r => r.RecognizedAmount).HasColumnType("decimal(18,2)");
            e.Property(r => r.DeferredAmount).HasColumnType("decimal(18,2)");
            e.Property(r => r.Status).HasMaxLength(20).IsRequired();
            e.HasIndex(r => r.SubscriptionId);
            e.HasIndex(r => new { r.TenantId, r.SubscriptionId, r.PeriodStart }).IsUnique();
            e.HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
            e.Ignore(r => r.DomainEvents);
        });

        modelBuilder.Entity<SubscriptionSupportTicket>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.CustomerName).HasMaxLength(300).IsRequired();
            e.Property(t => t.CustomerEmail).HasMaxLength(300).IsRequired();
            e.Property(t => t.Subject).HasMaxLength(500).IsRequired();
            e.Property(t => t.Description).HasMaxLength(4000).IsRequired();
            e.Property(t => t.Status).HasMaxLength(20).IsRequired();
            e.Property(t => t.Priority).HasMaxLength(20).IsRequired();
            e.Property(t => t.Resolution).HasMaxLength(2000);
            e.HasIndex(t => t.SubscriptionId);
            e.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
            e.Ignore(t => t.DomainEvents);
        });

        modelBuilder.Entity<SubscriptionTicketComment>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Body).HasMaxLength(4000).IsRequired();
            e.Property(c => c.AuthorName).HasMaxLength(300).IsRequired();
            e.Property(c => c.AuthorType).HasMaxLength(20).IsRequired();
            e.HasIndex(c => c.TicketId);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
            e.Ignore(c => c.DomainEvents);
        });
    }
}
