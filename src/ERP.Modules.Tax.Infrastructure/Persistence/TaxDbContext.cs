using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxSlabs;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class TaxDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public TaxDbContext(DbContextOptions<TaxDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<TaxSlab> TaxSlabs => Set<TaxSlab>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("tax"); // §4 — own schema, distinct from "hr"/"payroll"/"benefits"
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaxDbContext).Assembly);

        modelBuilder.Entity<TaxSlab>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
    }
}
