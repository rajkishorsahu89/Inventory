namespace ERP.Platform.Users;

public class UserModuleAccess
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string ModuleCode { get; private set; } = default!;

    private UserModuleAccess() { }

    public static UserModuleAccess Create(Guid userId, Guid organisationId, string moduleCode)
        => new() { Id = Guid.NewGuid(), UserId = userId, OrganisationId = organisationId, ModuleCode = moduleCode };
}
