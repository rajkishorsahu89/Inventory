using ERP.Modules.Pos.Application;
using ERP.Modules.Pos.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Pos.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPosModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PosDbContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("Erp"));
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        services.AddScoped<IPosService, PosService>();

        return services;
    }
}
