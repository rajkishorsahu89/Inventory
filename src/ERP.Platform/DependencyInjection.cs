using ERP.Platform.Authorization;
using ERP.Platform.Entitlement;
using ERP.Platform.Persistence;
using ERP.Platform.Staff;
using ERP.Platform.Subscriptions;
using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Platform;

public static class DependencyInjection
{
    public static IServiceCollection AddPlatform(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PlatformDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Erp")));

        services.AddScoped<IEntitlementService, EntitlementService>();
        services.AddScoped<SubscriptionService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IPlatformStaffUserService, PlatformStaffUserService>();

        return services;
    }
}
