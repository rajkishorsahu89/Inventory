using ERP.Modules.Quality.Application;
using ERP.Modules.Quality.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Quality.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddQualityModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<QualityDbContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("Erp"));
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });
        services.AddScoped<IQualityService, QualityService>();
        return services;
    }
}
