namespace ERP.Platform.Staff;

public interface IPlatformStaffUserService
{
    Task<PlatformStaffUser?> FindByEmail(string email, CancellationToken cancellationToken);
    Task<Guid> Create(string email, string firstName, string lastName, string password, CancellationToken cancellationToken);
    bool VerifyPassword(PlatformStaffUser user, string password);
}
