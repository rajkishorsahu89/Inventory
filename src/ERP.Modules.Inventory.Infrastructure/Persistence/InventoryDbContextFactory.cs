using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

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
            .UseSqlServer("Server=.\\SQLEXPRESS;Database=ErpDb;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new InventoryDbContext(opts, new DesignTimeTenantContext());
    }
}
