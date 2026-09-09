using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Modules.PlatformAdmin.Application.Organisations;
using ERP.Modules.PlatformAdmin.Application.Organisations.ListOrganisations;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.PlatformAdmin.Infrastructure;

public static class DependencyInjection
{
    // Note: no AddDbContext here — this module deliberately reuses the PlatformDbContext
    // already registered by ERP.Platform's AddPlatform(), rather than owning its own.
    // PlatformAdmin manages Platform's own data; it isn't a separate bounded context
    // with its own persistence, it's an alternate (cross-tenant) entry point onto it.
    public static IServiceCollection AddPlatformAdminModule(this IServiceCollection services)
    {
        services.AddScoped<IOrganisationAdminReadService, OrganisationAdminReadService>();
        services.AddScoped<IOrganisationAdminRepository, OrganisationAdminRepository>();
        services.AddScoped<IPlatformAuditLogger, PlatformAuditLogger>();
        services.AddScoped<IPlatformAuditReadService, PlatformAuditReadService>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(ListOrganisationsQuery).Assembly));
        services.AddValidatorsFromAssembly(typeof(ListOrganisationsQuery).Assembly);

        return services;
    }
}
