using ERP.BuildingBlocks.Domain;
using ERP.Platform.Authorization;
using ERP.Platform.Entitlement;
using ERP.Platform.Organisations;
using ERP.Platform.Persistence;
using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Subscriptions;

// §3.7: signup creates the Organisation, starts a 14-day trial, activates the
// selected plan's modules, and grants an Admin role — no payment method required.
// Supersedes what used to be ad-hoc in DevTenantSeeder; the dev token endpoint now
// calls this same path instead of duplicating it.
public class SubscriptionService
{
    private const int TrialDays = 14;

    private readonly PlatformDbContext _db;

    public SubscriptionService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task SignUp(
        Guid organisationId, Guid adminUserId, string organisationName, string planCode,
        string email, string password, string firstName, string lastName, CancellationToken cancellationToken)
    {
        var alreadyExists = await _db.Organisations.AnyAsync(o => o.Id == organisationId, cancellationToken);
        if (alreadyExists)
            return; // idempotent — signup already happened for this org

        var plan = PlanCatalog.Get(planCode);

        _db.Organisations.Add(Organisation.CreateWithId(organisationId, organisationName));
        _db.OrganisationSubscriptions.Add(OrganisationSubscription.StartTrial(organisationId, planCode, TrialDays));

        foreach (var moduleCode in plan.ModuleCodes)
            _db.OrganisationModules.Add(OrganisationModule.Activate(organisationId, moduleCode));

        var adminRole = Role.Create(organisationId, "Admin", isSystem: true);
        foreach (var permission in plan.PermissionCodes)
            adminRole.Grant(permission);
        _db.Roles.Add(adminRole);

        // Seeded up front, not lazily on first invite, so Invite always has
        // somewhere real to assign a restricted teammate to.
        var employeeRole = Role.Create(organisationId, "Employee", isSystem: true);
        foreach (var permission in PlanCatalog.EmployeeRolePermissionCodes)
            employeeRole.Grant(permission);
        _db.Roles.Add(employeeRole);

        // A real middle tier (§ manager-scoped leave approval / "my team" view) —
        // see PlanCatalog.ManagerRolePermissionCodes.
        var managerRole = Role.Create(organisationId, "Manager", isSystem: true);
        foreach (var permission in PlanCatalog.ManagerRolePermissionCodes)
            managerRole.Grant(permission);
        _db.Roles.Add(managerRole);

        var adminUser = User.Create(adminUserId, organisationId, email, firstName, lastName, PasswordHasher.Hash(password));
        _db.Users.Add(adminUser);
        _db.UserRoles.Add(UserRole.Assign(adminUserId, adminRole.Id, organisationId));

        await _db.SaveChangesAsync(cancellationToken);
    }

    // Called by TrialExpiryWorker (ERP.Workers). Returns how many were expired, for
    // the worker's own logging — not a domain concept, just operational visibility.
    public async Task<int> ExpireDueTrials(CancellationToken cancellationToken)
    {
        var due = await _db.OrganisationSubscriptions
            .Where(s => s.Status == SubscriptionStatus.Trial && s.TrialEndsAt <= DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        foreach (var subscription in due)
        {
            subscription.Expire();

            var modules = await _db.OrganisationModules
                .Where(m => m.OrganisationId == subscription.OrganisationId && m.IsActive)
                .ToListAsync(cancellationToken);

            foreach (var module in modules)
                module.Deactivate();
        }

        if (due.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);

        return due.Count;
    }

    public async Task ExtendTrial(Guid organisationId, int additionalDays, CancellationToken cancellationToken)
    {
        var subscription = await _db.OrganisationSubscriptions
            .SingleOrDefaultAsync(s => s.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("No subscription found for this organisation.");

        subscription.ExtendTrial(additionalDays);
        await _db.SaveChangesAsync(cancellationToken);
    }

    // Idempotent additive sync: grants any permissions the plan defines that the
    // Admin role is currently missing. Never revokes — call from a dev endpoint or
    // after PlanCatalog gains new permission codes so existing orgs stay current.
    public async Task SyncAdminRolePermissionsAsync(Guid organisationId, CancellationToken cancellationToken)
    {
        var subscription = await _db.OrganisationSubscriptions
            .SingleOrDefaultAsync(s => s.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("No subscription found for this organisation.");

        var plan = PlanCatalog.Get(subscription.PlanCode);

        var adminRole = await _db.Roles
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.Name == "Admin", cancellationToken)
            ?? throw new DomainException("Admin role not found.");

        var current = adminRole.Permissions.Select(p => p.PermissionCode).ToHashSet();
        foreach (var code in plan.PermissionCodes.Where(c => !current.Contains(c)))
            adminRole.Grant(code);

        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<OrganisationSubscription?> GetSubscription(Guid organisationId, CancellationToken cancellationToken)
        => _db.OrganisationSubscriptions.AsNoTracking().SingleOrDefaultAsync(s => s.OrganisationId == organisationId, cancellationToken);

    // Converts to paid. Also restores any of the plan's modules a prior Expire/Cancel
    // had switched off, so "Activate" actually hands the tenant working access back
    // rather than just flipping a status label.
    public async Task Activate(Guid organisationId, CancellationToken cancellationToken)
    {
        var subscription = await _db.OrganisationSubscriptions
            .SingleOrDefaultAsync(s => s.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("No subscription found for this organisation.");

        subscription.Activate();

        var plan = PlanCatalog.Get(subscription.PlanCode);
        var modules = await _db.OrganisationModules
            .Where(m => m.OrganisationId == organisationId && !m.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var module in modules.Where(m => plan.ModuleCodes.Contains(m.ModuleCode)))
            module.Reactivate();

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task Reactivate(Guid organisationId, CancellationToken cancellationToken)
    {
        var subscription = await _db.OrganisationSubscriptions
            .SingleOrDefaultAsync(s => s.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("No subscription found for this organisation.");

        subscription.Reactivate();

        var plan = PlanCatalog.Get(subscription.PlanCode);
        var modules = await _db.OrganisationModules
            .Where(m => m.OrganisationId == organisationId && !m.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var module in modules.Where(m => plan.ModuleCodes.Contains(m.ModuleCode)))
            module.Reactivate();

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task Suspend(Guid organisationId, CancellationToken cancellationToken)
    {
        var subscription = await _db.OrganisationSubscriptions
            .SingleOrDefaultAsync(s => s.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("No subscription found for this organisation.");

        subscription.Suspend();
        await _db.SaveChangesAsync(cancellationToken);
    }

    // Unlike Suspend (a grace period), Cancel actually cuts access — same module
    // teardown ExpireDueTrials does for a lapsed trial.
    public async Task Cancel(Guid organisationId, CancellationToken cancellationToken)
    {
        var subscription = await _db.OrganisationSubscriptions
            .SingleOrDefaultAsync(s => s.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("No subscription found for this organisation.");

        subscription.Cancel();

        var modules = await _db.OrganisationModules
            .Where(m => m.OrganisationId == organisationId && m.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var module in modules)
            module.Deactivate();

        await _db.SaveChangesAsync(cancellationToken);
    }
}
