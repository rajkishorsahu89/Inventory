namespace ERP.Platform.Users;

public interface IUserService
{
    Task<User?> FindByEmail(string email, CancellationToken cancellationToken);
    Task<User?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserSummary>> GetForOrganisation(Guid organisationId, CancellationToken cancellationToken);
    Task<Guid> Invite(Guid organisationId, string email, string firstName, string lastName, string password, string roleName, CancellationToken cancellationToken);
    bool VerifyPassword(User user, string password);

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
}
