using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Benefits.Domain.EsiProfiles;
using ERP.Modules.Benefits.Domain.InsuranceEnrollments;
using ERP.Modules.Benefits.Domain.InsurancePlans;
using ERP.Modules.Benefits.Domain.PfProfiles;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence;

public class BenefitsDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public BenefitsDbContext(DbContextOptions<BenefitsDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<EmployeePfProfile> EmployeePfProfiles => Set<EmployeePfProfile>();
    public DbSet<EmployeeEsiProfile> EmployeeEsiProfiles => Set<EmployeeEsiProfile>();
    public DbSet<InsurancePlan> InsurancePlans => Set<InsurancePlan>();
    public DbSet<InsuranceEnrollment> InsuranceEnrollments => Set<InsuranceEnrollment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("benefits"); // §4 — own schema, distinct from "hr"/"payroll"
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BenefitsDbContext).Assembly);

        modelBuilder.Entity<EmployeePfProfile>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<EmployeeEsiProfile>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<InsurancePlan>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<InsuranceEnrollment>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
    }
}
