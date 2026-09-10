namespace ERP.Platform.Users;

public interface IUserService
{
    Task<User?> FindByEmail(string email, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserSummary>> GetForOrganisation(Guid organisationId, CancellationToken cancellationToken);
    Task<Guid> Invite(Guid organisationId, string email, string firstName, string lastName, string password, string roleName, CancellationToken cancellationToken);
    bool VerifyPassword(User user, string password);
}
