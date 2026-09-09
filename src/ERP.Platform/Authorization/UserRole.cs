namespace ERP.Platform.Authorization;

public class UserRole
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public Guid OrganisationId { get; private set; }

    private UserRole()
    {
        // EF Core
    }

    public static UserRole Assign(Guid userId, Guid roleId, Guid organisationId)
        => new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            RoleId = roleId,
            OrganisationId = organisationId
        };
}
