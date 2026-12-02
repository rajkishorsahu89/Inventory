using ERP.Platform.Announcements;
using ERP.Platform.Audit;
using ERP.Platform.Authorization;
using ERP.Platform.Billing;
using ERP.Platform.Documents;
using ERP.Platform.Email;
using ERP.Platform.Entitlement;
using ERP.Platform.Notifications;
using ERP.Platform.Organisations;
using ERP.Platform.Sessions;
using ERP.Platform.Staff;
using ERP.Platform.Subscriptions;
using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Persistence;

public class PlatformDbContext : DbContext
{
    public PlatformDbContext(DbContextOptions<PlatformDbContext> options) : base(options)
    {
    }

    public DbSet<Organisation> Organisations => Set<Organisation>();
    public DbSet<AiReportHistory> AiReportHistory => Set<AiReportHistory>();
    public DbSet<OrganisationModule> OrganisationModules => Set<OrganisationModule>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserModuleAccess> UserModuleAccess => Set<UserModuleAccess>();
    public DbSet<PlatformAuditLog> PlatformAuditLog => Set<PlatformAuditLog>();
    public DbSet<TenantActivityLog> TenantActivityLog => Set<TenantActivityLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<OrganisationSubscription> OrganisationSubscriptions => Set<OrganisationSubscription>();
    public DbSet<User> Users => Set<User>();
    public DbSet<MfaBackupCode> MfaBackupCodes => Set<MfaBackupCode>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<PlatformStaffUser> PlatformStaffUsers => Set<PlatformStaffUser>();
    public DbSet<StaffPasswordResetToken> StaffPasswordResetTokens => Set<StaffPasswordResetToken>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<PlatformStaffSession> PlatformStaffSessions => Set<PlatformStaffSession>();
    public DbSet<PlatformStaffMfaBackupCode> PlatformStaffMfaBackupCodes => Set<PlatformStaffMfaBackupCode>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<OrganisationDocument> OrganisationDocuments => Set<OrganisationDocument>();
    public DbSet<Communication> Communications => Set<Communication>();
    public DbSet<EmailAccount> EmailAccounts => Set<EmailAccount>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<SavedEmailTemplate> SavedEmailTemplates => Set<SavedEmailTemplate>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<SubscribedAddOn> SubscribedAddOns => Set<SubscribedAddOn>();
    public DbSet<SsoConfiguration> SsoConfigurations => Set<SsoConfiguration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("platform");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlatformDbContext).Assembly);
    }
}
