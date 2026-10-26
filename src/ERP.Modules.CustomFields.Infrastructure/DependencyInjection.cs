using ERP.Modules.CustomFields.Application;
using ERP.Modules.CustomFields.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.CustomFields.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCustomFieldsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<CustomFieldsDbContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("Erp"));
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        services.AddScoped<ICustomFieldsService, CustomFieldsService>();

        return services;
    }
}
