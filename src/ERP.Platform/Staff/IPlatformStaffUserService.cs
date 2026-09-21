namespace ERP.Platform.Staff;

public interface IPlatformStaffUserService
{
    Task<PlatformStaffUser?> FindByEmail(string email, CancellationToken cancellationToken);
    Task<PlatformStaffUser?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PlatformStaffUserSummary>> GetAll(CancellationToken cancellationToken);
    Task<Guid> Create(string email, string firstName, string lastName, string password, StaffRole role, CancellationToken cancellationToken);
    bool VerifyPassword(PlatformStaffUser user, string password);

    Task Deactivate(Guid staffUserId, CancellationToken cancellationToken);
    Task Reactivate(Guid staffUserId, CancellationToken cancellationToken);

    Task<(string Secret, string OtpAuthUri)> EnrollMfa(Guid staffUserId, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>?> ConfirmMfa(Guid staffUserId, string code, CancellationToken cancellationToken);
    Task<bool> DisableMfa(Guid staffUserId, string password, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> RegenerateBackupCodes(Guid staffUserId, string password, CancellationToken cancellationToken);
    Task<bool> VerifyMfaCode(PlatformStaffUser user, string code, CancellationToken cancellationToken);

    // Self-service, mirroring ERP.Platform.Users.IUserService.ChangePassword.
    Task<bool> ChangePassword(Guid staffUserId, string currentPassword, string newPassword, CancellationToken cancellationToken);

    // Self-service "forgot password" via a one-time emailed link, mirroring the
    // customer-org version — silent on an unknown/inactive email.
    Task RequestPasswordReset(string email, CancellationToken cancellationToken);
    Task<bool> ResetPasswordWithToken(string email, string token, string newPassword, CancellationToken cancellationToken);
}

public record PlatformStaffUserSummary(Guid Id, string Email, string FirstName, string LastName, DateTime CreatedAt, bool IsActive, StaffRole Role);
