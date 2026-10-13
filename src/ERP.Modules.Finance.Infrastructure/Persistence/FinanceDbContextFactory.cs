using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.Finance.Infrastructure.Persistence;

file sealed class DesignTimeTenantContext : ITenantContext
{
    public Guid TenantId => Guid.Empty;
}

public class FinanceDbContextFactory : IDesignTimeDbContextFactory<FinanceDbContext>
{
    public FinanceDbContext CreateDbContext(string[] args)
    {
        var opts = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseSqlServer("Server=.\\SQLEXPRESS;Database=ErpDb;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new FinanceDbContext(opts, new DesignTimeTenantContext());
    }
}
