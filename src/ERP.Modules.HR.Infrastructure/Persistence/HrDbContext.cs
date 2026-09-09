using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Attendance;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class HrDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public HrDbContext(DbContextOptions<HrDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Default schema is "hr" (§4); Attendance opts into its own "attendance"
        // schema via its own configuration even though it lives in this same
        // DbContext/module project (§6.2 — Attendance is a subdomain of HR, not a
        // separate bounded context).
        modelBuilder.HasDefaultSchema("hr");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HrDbContext).Assembly);

        // Shared-schema multi-tenancy (§4 of the architecture plan): every query is
        // implicitly scoped to the current tenant so a handler can never leak
        // cross-tenant data by forgetting a filter.
        modelBuilder.Entity<Employee>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AttendanceRecord>().HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<LeaveRequest>().HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
    }
}
