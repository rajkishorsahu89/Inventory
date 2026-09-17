using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;
using ERP.Modules.Tax.Domain.TaxDeclarations;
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
    public DbSet<EmployeeTaxDeclaration> EmployeeTaxDeclarations => Set<EmployeeTaxDeclaration>();
    public DbSet<PriorEmployerIncome> PriorEmployerIncomes => Set<PriorEmployerIncome>();
    public DbSet<ProfessionalTaxSlab> ProfessionalTaxSlabs => Set<ProfessionalTaxSlab>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("tax"); // §4 — own schema, distinct from "hr"/"payroll"/"benefits"
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaxDbContext).Assembly);

        modelBuilder.Entity<TaxSlab>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<EmployeeTaxDeclaration>().HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<PriorEmployerIncome>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ProfessionalTaxSlab>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
    }
}
