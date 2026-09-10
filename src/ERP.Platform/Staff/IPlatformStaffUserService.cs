namespace ERP.Platform.Staff;

public interface IPlatformStaffUserService
{
    Task<PlatformStaffUser?> FindByEmail(string email, CancellationToken cancellationToken);
    Task<PlatformStaffUser?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PlatformStaffUserSummary>> GetAll(CancellationToken cancellationToken);
    Task<Guid> Create(string email, string firstName, string lastName, string password, CancellationToken cancellationToken);
    bool VerifyPassword(PlatformStaffUser user, string password);

    // Self-service, mirroring ERP.Platform.Users.IUserService.ChangePassword — no
    // self-service signup or "forgot password" flow exists for staff either, they're
    // provisioned by an existing staff member (see StaffController.Invite).
    Task<bool> ChangePassword(Guid staffUserId, string currentPassword, string newPassword, CancellationToken cancellationToken);
}

public record PlatformStaffUserSummary(Guid Id, string Email, string FirstName, string LastName, DateTime CreatedAt, bool IsActive);
