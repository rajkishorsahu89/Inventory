using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.BuildingBlocks.Security;
using ERP.Infrastructure.Identity;
using ERP.Infrastructure.MultiTenancy;
using ERP.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddErpInfrastructure(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        // Register the concrete type so background workers can resolve and call SetTenantId().
        // ITenantContext resolves to the same scoped instance so all downstream code is unaffected.
        services.AddScoped<OverridableTenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<OverridableTenantContext>());
        services.AddScoped<ICurrentUserContext, CurrentUserContext>();
        services.AddScoped<ICurrentCandidateContext, CurrentCandidateContext>();
        services.AddScoped<ICurrentSupplierContext, CurrentSupplierContext>();
        services.AddScoped<ICurrentCustomerContext, CurrentCustomerContext>();

        // Named application so the key ring (and therefore what ISecretProtector
        // can decrypt) is stable regardless of which process/host name happens to
        // start it — otherwise ASP.NET Core's default isolation key is derived
        // from the content root path, which is fragile across deployments.
        services.AddDataProtection().SetApplicationName("AdvancedERP");
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();

        return services;
    }
}
