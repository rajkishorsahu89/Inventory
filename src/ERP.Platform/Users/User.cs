namespace ERP.Platform.Users;

// A real, credentialed account — distinct from the bare UserId GUIDs that
// UserRole/RolePermission checks operate on. Email is unique across the whole
// system (not just per-org) so login can resolve "which org is this person in"
// from the credential alone, matching how a person with one email belongs to one
// organisation in this MVP (no cross-org membership yet).
public class User
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string Email { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private User()
    {
        // EF Core
    }

    public static User Create(Guid id, Guid organisationId, string email, string firstName, string lastName, string passwordHash)
        => new()
        {
            Id = id,
            OrganisationId = organisationId,
            Email = email.Trim().ToLowerInvariant(),
            FirstName = firstName,
            LastName = lastName,
            PasswordHash = passwordHash,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

    public void Deactivate() => IsActive = false;
}
