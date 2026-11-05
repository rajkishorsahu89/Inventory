using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

file sealed class DesignTimeTenantContext : ITenantContext
{
    public Guid TenantId => Guid.Empty;
}

public class PayrollDbContextFactory : IDesignTimeDbContextFactory<PayrollDbContext>
{
    public PayrollDbContext CreateDbContext(string[] args)
    {
        var opts = new DbContextOptionsBuilder<PayrollDbContext>()
            .UseSqlServer("Server=.\\SQLEXPRESS;Database=ErpDb;Trusted_Connection=True;TrustServerCertificate=True")
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;
        return new PayrollDbContext(opts, new DesignTimeTenantContext());
    }
}
