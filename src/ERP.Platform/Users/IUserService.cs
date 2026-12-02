namespace ERP.Platform.Users;

public interface IUserService
{
    Task<User?> FindByEmail(string email, CancellationToken cancellationToken);
    Task<User?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserSummary>> GetForOrganisation(Guid organisationId, CancellationToken cancellationToken);

    // General-purpose "who should be notified about X" resolution — any active user
    // in the org holding a role that grants permissionCode, regardless of which
    // role (there's no single canonical "admin" role name to rely on; a tenant can
    // grant this permission to a custom role too). First consumer is
    // DeadDeviceAlertWorker (ERP.Workers), resolving BiometricDevice.Manage holders.
    Task<IReadOnlyList<UserSummary>> GetUsersWithPermission(Guid organisationId, string permissionCode, CancellationToken cancellationToken);
    Task<Guid> Invite(Guid organisationId, string email, string firstName, string lastName, string password, string roleName, CancellationToken cancellationToken);

    // HR's "invite on create employee" path — generates the password itself
    // rather than taking one from the caller. Returns null (instead of throwing)
    // if the email already has a login or roleName doesn't exist for this org.
    Task<Guid?> InviteEmployee(Guid organisationId, string email, string firstName, string lastName, string roleName, CancellationToken cancellationToken);

    bool VerifyPassword(User user, string password);

    // Self-service: requires proving the current password.
    Task<bool> ChangePassword(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken);

    // Admin-assisted reset for a teammate who's locked out and can't get to their
    // own email (or a break-glass override) — scoped to organisationId so one org's
    // admin can never reset a user outside their own org. RequestPasswordReset /
    // ResetPasswordWithToken below is the real self-service path most people should
    // use now that email exists.
    Task ResetPassword(Guid organisationId, Guid userId, string newPassword, CancellationToken cancellationToken);

    // Swaps the user's current role to a different one in the same org. Removes all
    // existing UserRole rows for this user in this org and adds the new role. Throws
    // DomainException if the role name doesn't exist for the org.
    Task ChangeRole(Guid organisationId, Guid userId, string roleName, CancellationToken cancellationToken);

    // Manual suspension by an org Admin — distinct from EmployeeOffboardedEventHandler,
    // which deactivates a login automatically as a side effect of HR offboarding but
    // only for users linked to an Employee record. This is the direct path, for
    // suspending anyone (including an account never linked to HR at all), and also
    // revokes every active session so a deactivated user's already-issued JWT stops
    // working on its very next request instead of sitting valid until it naturally
    // expires. Reactivate is the deliberate undo — flipping IsActive by hand in the
    // database is not an acceptable substitute for a real action either way.
    Task Deactivate(Guid organisationId, Guid userId, CancellationToken cancellationToken);
    Task Reactivate(Guid organisationId, Guid userId, CancellationToken cancellationToken);

    // Sets the branch-access restriction for a user. Null/empty = no restriction (see all).
    Task SetBranchScope(Guid organisationId, Guid userId, IEnumerable<Guid>? branchIds, CancellationToken cancellationToken);

    // Self-service "forgot password" via a one-time emailed link. RequestPasswordReset
    // is silent on an unknown/inactive email (no enumeration oracle) — the caller
    // always shows the same "check your email" message either way.
    Task RequestPasswordReset(string email, CancellationToken cancellationToken);
    Task<bool> ResetPasswordWithToken(string email, string token, string newPassword, CancellationToken cancellationToken);

    // Local TOTP MFA (§6.6 — external Entra federation deferred, this is the local
    // fallback). EnrollMfa can be called again before ConfirmMfa to restart with a
    // fresh secret (e.g. the user lost the first QR/code); it never touches
    // MfaEnabled until a code is actually confirmed.
    Task<(string Secret, string OtpAuthUri)> EnrollMfa(Guid userId, CancellationToken cancellationToken);

    // Returns the plaintext one-time backup codes on success (null on a bad code) —
    // the only moment they're ever visible; only their hashes are persisted.
    Task<IReadOnlyList<string>?> ConfirmMfa(Guid userId, string code, CancellationToken cancellationToken);
    Task<bool> DisableMfa(Guid userId, string password, CancellationToken cancellationToken);

    // Invalidates any unused backup codes and issues a fresh set — for "I used them
    // all up" or "I think mine leaked", not part of initial enrollment.
    Task<IReadOnlyList<string>> RegenerateBackupCodes(Guid userId, string password, CancellationToken cancellationToken);

    // Accepts either a live TOTP code or an unused backup code (consuming it if so)
    // — the single place both login and any future MFA-gated action should check
    // against, so the fallback logic only exists once.
    Task<bool> VerifyMfaCode(User user, string code, CancellationToken cancellationToken);

    // True when this user's org requires MFA (Organisation.RequireMfaForAllUsers)
    // and this user hasn't set it up yet — the single check both MeController's own
    // status endpoint and MfaEnforcementFilter need, done as one joined query
    // rather than two round trips (fetch org policy, fetch user) per request.
    Task<bool> RequiresMfaSetup(Guid userId, CancellationToken cancellationToken);

    // True when this user's password was system-generated (HR's employee-invite
    // flow) and hasn't been changed yet — the counterpart PasswordChangeEnforcementFilter
    // checks alongside RequiresMfaSetup.
    Task<bool> RequiresPasswordChange(Guid userId, CancellationToken cancellationToken);
}
