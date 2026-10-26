using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ERP.Modules.CustomFields.Infrastructure.Persistence;

file sealed class DesignTimeTenantContext : ITenantContext
{
    public Guid TenantId => Guid.Empty;
}

public class CustomFieldsDbContextFactory : IDesignTimeDbContextFactory<CustomFieldsDbContext>
{
    public CustomFieldsDbContext CreateDbContext(string[] args)
    {
        var opts = new DbContextOptionsBuilder<CustomFieldsDbContext>()
            .UseSqlServer("Server=.\\SQLEXPRESS;Database=ErpDb;Trusted_Connection=True;TrustServerCertificate=True")
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;
        return new CustomFieldsDbContext(opts, new DesignTimeTenantContext());
    }
}
