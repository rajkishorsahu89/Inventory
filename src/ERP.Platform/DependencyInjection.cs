using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Announcements;
using ERP.Platform.Audit;
using ERP.Platform.Authorization;
using ERP.Platform.Billing;
using ERP.Platform.Documents;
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
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Platform;

public static class DependencyInjection
{
    public static IServiceCollection AddPlatform(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PlatformDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Erp"))
                   .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)));

        services.AddScoped<IEntitlementService, EntitlementService>();
        services.AddScoped<IOrganisationDirectory, OrganisationDirectory>();
        services.AddScoped<IOrganisationComplianceService, OrganisationComplianceService>();
        services.AddScoped<IOrganisationProfileService, OrganisationProfileService>();
        services.AddScoped<IOrganisationTimeZoneProvider, OrganisationTimeZoneProvider>();
        services.AddScoped<IOrganisationSecurityPolicyService, OrganisationSecurityPolicyService>();
        services.AddScoped<ISsoConfigurationService, SsoConfigurationService>();
        services.AddScoped<IOrganisationAiSettingsService, OrganisationAiSettingsService>();
        services.AddScoped<IOrganisationActivitySettingsService, OrganisationActivitySettingsService>();
        services.AddScoped<IOrganisationWorkScheduleService, OrganisationWorkScheduleService>();
        services.AddScoped<IAiReportHistoryService, AiReportHistoryService>();
        services.AddScoped<SubscriptionService>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddHttpClient<RazorpayClient>(client =>
        {
            client.BaseAddress = new Uri("https://api.razorpay.com/v1/");
        });
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICurrentUserBranchScope, CurrentUserBranchScope>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IModuleAccessService, ModuleAccessService>();
        services.AddScoped<IPlatformStaffUserService, PlatformStaffUserService>();
        services.AddScoped<TenantActivityLogger>();
        services.AddScoped<ITenantActivityLogger>(sp => sp.GetRequiredService<TenantActivityLogger>());
        services.AddScoped<ITenantActivityReadService>(sp => sp.GetRequiredService<TenantActivityLogger>());
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationBroadcaster, NotificationBroadcaster>();
        services.AddScoped<IAnnouncementService, AnnouncementService>();
        services.AddScoped<IOrganisationDocumentService, OrganisationDocumentService>();
        services.AddScoped<IOrganisationDocumentStorage, LocalOrganisationDocumentStorage>();
        services.AddScoped<IUserSessionService, UserSessionService>();
        services.AddScoped<IPlatformStaffSessionService, PlatformStaffSessionService>();
        services.AddScoped<ICommunicationService, CommunicationService>();
        services.AddScoped<IEmailAccountService, EmailAccountService>();
        services.AddScoped<IEmailTemplateService, EmailTemplateService>();
        services.AddScoped<ISavedEmailTemplateService, SavedEmailTemplateService>();

        // Real transport only once a real Azure Communication Services connection
        // string is configured; otherwise every email-sending code path still runs,
        // it just logs instead of actually sending (see LoggingEmailSender). Every
        // caller of IEmailSender actually gets PersistingEmailSender, which wraps
        // whichever of these is the real transport and records every send (and any
        // failure) to the Communications log — see PersistingEmailSender's comment.
        var acsConnectionString = configuration["AzureCommunicationServices:ConnectionString"];
        if (!string.IsNullOrWhiteSpace(acsConnectionString))
            services.AddScoped<AzureEmailSender>();
        else
            services.AddScoped<LoggingEmailSender>();

        services.AddScoped(sp =>
        {
            IEmailSender inner = !string.IsNullOrWhiteSpace(acsConnectionString)
                ? sp.GetRequiredService<AzureEmailSender>()
                : sp.GetRequiredService<LoggingEmailSender>();
            return new PersistingEmailSender(inner, sp.GetRequiredService<PlatformDbContext>(), sp.GetRequiredService<ITenantContext>());
        });
        services.AddScoped<IEmailSender>(sp => sp.GetRequiredService<PersistingEmailSender>());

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
