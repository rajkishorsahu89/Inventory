using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("hr");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HrDbContext).Assembly);

        // Shared-schema multi-tenancy (§4 of the architecture plan): every query is
        // implicitly scoped to the current tenant so a handler can never leak
        // cross-tenant data by forgetting a filter.
        modelBuilder.Entity<Employee>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
    }
}
