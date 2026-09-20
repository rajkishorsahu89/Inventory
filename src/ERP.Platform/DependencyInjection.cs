using ERP.Platform.Announcements;
using ERP.Platform.Audit;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using ERP.Platform.Entitlement;
using ERP.Platform.Notifications;
using ERP.Platform.Organisations;
using ERP.Platform.Persistence;
using ERP.Platform.Sessions;
using ERP.Platform.Staff;
using ERP.Platform.Subscriptions;
using ERP.Platform.Users;
using MediatR;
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
        services.AddScoped<IOrganisationDirectory, OrganisationDirectory>();
        services.AddScoped<IOrganisationComplianceService, OrganisationComplianceService>();
        services.AddScoped<IOrganisationProfileService, OrganisationProfileService>();
        services.AddScoped<IOrganisationSecurityPolicyService, OrganisationSecurityPolicyService>();
        services.AddScoped<SubscriptionService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IPlatformStaffUserService, PlatformStaffUserService>();
        services.AddScoped<TenantActivityLogger>();
        services.AddScoped<ITenantActivityLogger>(sp => sp.GetRequiredService<TenantActivityLogger>());
        services.AddScoped<ITenantActivityReadService>(sp => sp.GetRequiredService<TenantActivityLogger>());
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAnnouncementService, AnnouncementService>();
        services.AddScoped<IUserSessionService, UserSessionService>();

        // Real transport only once a real Azure Communication Services connection
        // string is configured; otherwise every email-sending code path still runs,
        // it just logs instead of actually sending (see LoggingEmailSender).
        var acsConnectionString = configuration["AzureCommunicationServices:ConnectionString"];
        if (!string.IsNullOrWhiteSpace(acsConnectionString))
            services.AddScoped<IEmailSender, AzureEmailSender>();
        else
            services.AddScoped<IEmailSender, LoggingEmailSender>();

        // ERP.Platform has no other MediatR usage (see UserService's plain-service
        // style, no CQRS here) — this call exists solely so IMediator.Publish (fired
        // from HR's UnitOfWork after SaveChanges, see ERP.Infrastructure.Events.
        // DomainEventDispatcher) finds EmployeeOffboardedEventHandler. Every module
        // that raises or handles a domain event registers its own assembly the same
        // way; MediatR's registration is additive across calls, not last-one-wins.
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        return services;
    }
}
