using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.HR.Infrastructure.Persistence;

// Used only by dotnet-ef tooling (migrations add/remove/etc.) at design time.
// Not registered in DI — the application uses the full HrDbContext registration in Program.cs.
public class HrDbContextFactory : IDesignTimeDbContextFactory<HrDbContext>
{
    public HrDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<HrDbContext>()
            .UseSqlServer("Server=np:\\\\.\\pipe\\MSSQL$SQLEXPRESS\\sql\\query;Database=ErpDb;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new HrDbContext(options, new DesignTimeTenantContext());
    }

    private sealed class DesignTimeTenantContext : ITenantContext
    {
        public Guid TenantId => Guid.Empty;
    }
}
