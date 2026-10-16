using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ERP.Modules.Inventory.Infrastructure.Persistence;

file sealed class DesignTimeTenantContext : ITenantContext
{
    public Guid TenantId => Guid.Empty;
}

public class InventoryDbContextFactory : IDesignTimeDbContextFactory<InventoryDbContext>
{
    public InventoryDbContext CreateDbContext(string[] args)
    {
        var opts = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlServer("Server=.\\SQLEXPRESS;Database=ErpDb;Trusted_Connection=True;TrustServerCertificate=True").ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;
        return new InventoryDbContext(opts, new DesignTimeTenantContext());
    }
}
