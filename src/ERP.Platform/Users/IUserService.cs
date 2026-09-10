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
    Task<bool> ConfirmMfa(Guid userId, string code, CancellationToken cancellationToken);
    Task<bool> DisableMfa(Guid userId, string password, CancellationToken cancellationToken);
}
