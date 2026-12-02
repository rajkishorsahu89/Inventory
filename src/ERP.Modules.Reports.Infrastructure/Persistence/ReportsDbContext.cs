using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Reports.Infrastructure.Persistence;

public class ScheduledReport : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public string Name { get; set; } = null!;
    public string ReportType { get; set; } = null!;
    public string Frequency { get; set; } = null!;
    public int? DayOfWeek { get; set; }
    public int? DayOfMonth { get; set; }
    public int SendHourUtc { get; set; }
    public string Recipients { get; set; } = null!;
    public string DeliveryChannel { get; set; } = "Email";
    public string? Parameters { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastRunAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ScheduledReportRun
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ReportId { get; set; }
    public DateTime RanAt { get; set; }
    public string Status { get; set; } = null!;
    public string? ErrorMessage { get; set; }
    public int RecipientCount { get; set; }
}

public class ReportsDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public ReportsDbContext(DbContextOptions<ReportsDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<ScheduledReport> ScheduledReports => Set<ScheduledReport>();
    public DbSet<ScheduledReportRun> ScheduledReportRuns => Set<ScheduledReportRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("reports");

        modelBuilder.Entity<ScheduledReport>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Name).HasMaxLength(200).IsRequired();
            e.Property(r => r.ReportType).HasMaxLength(50).IsRequired();
            e.Property(r => r.Frequency).HasMaxLength(20).IsRequired();
            e.Property(r => r.Recipients).HasMaxLength(1000).IsRequired();
            e.Property(r => r.DeliveryChannel).HasMaxLength(20).IsRequired().HasDefaultValue("Email");
            e.HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
            e.Ignore(r => r.DomainEvents);
        });

        modelBuilder.Entity<ScheduledReportRun>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Status).HasMaxLength(20).IsRequired();
            e.HasOne<ScheduledReport>().WithMany().HasForeignKey(r => r.ReportId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
