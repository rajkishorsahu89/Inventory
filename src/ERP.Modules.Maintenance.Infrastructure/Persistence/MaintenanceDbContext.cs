using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Maintenance.Infrastructure.Persistence;

public class MaintenanceSchedule : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public string Title { get; set; } = null!;
    public Guid? AssetId { get; set; }
    public string? AssetName { get; set; }
    public string Frequency { get; set; } = null!;
    public DateTime NextDueDate { get; set; }
    public DateTime? LastCompletedAt { get; set; }
    public string? AssignedTo { get; set; }
    public string? Instructions { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? PendingPoId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Meter-based scheduling
    public string ScheduleType { get; set; } = "Time";
    public string? MeterUnit { get; set; }
    public decimal? MeterThreshold { get; set; }
    public decimal? CurrentMeterReading { get; set; }
    public DateTime? LastMeterReadingAt { get; set; }
}

public class MaintenanceWorkOrder : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public string WorkOrderNumber { get; set; } = null!;
    public Guid? ScheduleId { get; set; }
    public Guid? AssetId { get; set; }
    public string? AssetName { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public string Status { get; set; } = "Open";
    public string Priority { get; set; } = "Normal";
    public string? AssignedTo { get; set; }
    public DateTime DueDate { get; set; }
    public decimal EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    // SLA tracking
    public int? SlaResponseHours { get; set; }
    public int? SlaResolutionHours { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public bool ResponseBreached { get; set; }
    public bool ResolutionBreached { get; set; }
}

public class MaintenanceScheduleMeterLog : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid ScheduleId { get; set; }
    public decimal ReadingValue { get; set; }
    public DateTime ReadingDate { get; set; }
    public string? ReadingBy { get; set; }
    public Guid? TriggeredWorkOrderId { get; set; }
}

public class MaintenancePartLine : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public Guid WorkOrderId { get; set; }
    public Guid? ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public decimal QtyRequired { get; set; }
    public string Unit { get; set; } = "pcs";
    public decimal QtyIssued { get; set; }
    public DateTime? IssuedAt { get; set; }
}

public class MaintenanceDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public MaintenanceDbContext(DbContextOptions<MaintenanceDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<MaintenanceSchedule> Schedules => Set<MaintenanceSchedule>();
    public DbSet<MaintenanceWorkOrder> WorkOrders => Set<MaintenanceWorkOrder>();
    public DbSet<MaintenanceScheduleMeterLog> MeterLogs => Set<MaintenanceScheduleMeterLog>();
    public DbSet<MaintenancePartLine> PartLines => Set<MaintenancePartLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("maintenance");

        modelBuilder.Entity<MaintenanceSchedule>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.Title).HasMaxLength(300).IsRequired();
            e.Property(s => s.AssetName).HasMaxLength(300);
            e.Property(s => s.Frequency).HasMaxLength(20).IsRequired();
            e.Property(s => s.AssignedTo).HasMaxLength(200);
            e.Property(s => s.Instructions).HasMaxLength(2000);
            e.HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
            e.Ignore(s => s.DomainEvents);
        });

        modelBuilder.Entity<MaintenanceWorkOrder>(e =>
        {
            e.HasKey(w => w.Id);
            e.Property(w => w.WorkOrderNumber).HasMaxLength(50).IsRequired();
            e.Property(w => w.AssetName).HasMaxLength(300);
            e.Property(w => w.Title).HasMaxLength(300).IsRequired();
            e.Property(w => w.Description).HasMaxLength(2000);
            e.Property(w => w.Status).HasMaxLength(20).IsRequired();
            e.Property(w => w.Priority).HasMaxLength(20).IsRequired();
            e.Property(w => w.AssignedTo).HasMaxLength(200);
            e.Property(w => w.EstimatedCost).HasColumnType("decimal(18,2)");
            e.Property(w => w.ActualCost).HasColumnType("decimal(18,2)");
            e.Property(w => w.Notes).HasMaxLength(2000);
            e.HasQueryFilter(w => w.TenantId == _tenantContext.TenantId);
            e.Ignore(w => w.DomainEvents);
        });

        modelBuilder.Entity<MaintenanceScheduleMeterLog>(e =>
        {
            e.ToTable("ScheduleMeterLogs");
            e.HasKey(m => m.Id);
            e.Property(m => m.ReadingValue).HasColumnType("decimal(18,4)");
            e.Property(m => m.ReadingBy).HasMaxLength(200);
            e.HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
            e.Ignore(m => m.DomainEvents);
        });

        modelBuilder.Entity<MaintenancePartLine>(e =>
        {
            e.ToTable("WorkOrderPartLines");
            e.HasKey(p => p.Id);
            e.Property(p => p.ProductName).HasMaxLength(300).IsRequired();
            e.Property(p => p.QtyRequired).HasColumnType("decimal(18,4)");
            e.Property(p => p.QtyIssued).HasColumnType("decimal(18,4)");
            e.Property(p => p.Unit).HasMaxLength(50);
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
            e.Ignore(p => p.DomainEvents);
        });

        modelBuilder.Entity<MaintenanceSchedule>(e =>
        {
            e.Property(s => s.ScheduleType).HasMaxLength(20).HasDefaultValue("Time");
            e.Property(s => s.MeterUnit).HasMaxLength(50);
            e.Property(s => s.MeterThreshold).HasColumnType("decimal(18,4)");
            e.Property(s => s.CurrentMeterReading).HasColumnType("decimal(18,4)");
        });
    }
}
