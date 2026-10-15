using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Projects.Application;
using ERP.Modules.Projects.Domain.Milestones;
using ERP.Modules.Projects.Domain.Notes;
using ERP.Modules.Projects.Domain.Projects;
using ERP.Modules.Projects.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class ProjectsDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public ProjectsDbContext(DbContextOptions<ProjectsDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
    public DbSet<Milestone> Milestones => Set<Milestone>();
    public DbSet<ProjectNote> Notes => Set<ProjectNote>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("projects");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProjectsDbContext).Assembly);

        modelBuilder.Entity<Project>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ProjectMember>().HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ProjectTask>().HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Milestone>().HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ProjectNote>().HasQueryFilter(n => n.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<TaskComment>().HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<TimeEntry>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.ProjectName).HasMaxLength(200).IsRequired();
            e.Property(t => t.EmployeeName).HasMaxLength(200).IsRequired();
            e.Property(t => t.Hours).HasColumnType("decimal(6,2)");
            e.Property(t => t.Description).HasMaxLength(500).IsRequired();
            e.Property(t => t.BillingRate).HasColumnType("decimal(18,4)");
            e.Property(t => t.Status).HasMaxLength(30).IsRequired();
            e.HasIndex(t => t.ProjectId);
            e.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        });
    }
}
