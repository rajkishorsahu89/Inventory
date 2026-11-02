using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Bonuses;
using ERP.Modules.Payroll.Domain.Loans;
using ERP.Modules.Payroll.Domain.Lop;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using ERP.Modules.Payroll.Domain.Reimbursements;
using ERP.Modules.Payroll.Domain.SalaryRevisions;
using ERP.Modules.Payroll.Domain.SalaryStructures;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class PayrollDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public PayrollDbContext(DbContextOptions<PayrollDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<SalaryStructure> SalaryStructures => Set<SalaryStructure>();
    public DbSet<SalaryRevisionRequest> SalaryRevisionRequests => Set<SalaryRevisionRequest>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<ReimbursementClaim> ReimbursementClaims => Set<ReimbursementClaim>();
    public DbSet<ReimbursementReceipt> ReimbursementReceipts => Set<ReimbursementReceipt>();
    public DbSet<ReimbursementPolicy> ReimbursementPolicies => Set<ReimbursementPolicy>();
    public DbSet<Bonus> Bonuses => Set<Bonus>();
    public DbSet<LopEntry> LopEntries => Set<LopEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("payroll"); // §4 — own schema
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PayrollDbContext).Assembly);

        modelBuilder.Entity<SalaryStructure>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<SalaryRevisionRequest>().HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<PayrollRun>().HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Loan>().HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ReimbursementClaim>().HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ReimbursementReceipt>().HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ReimbursementPolicy>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Bonus>().HasQueryFilter(b => b.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<LopEntry>().HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
    }
}
