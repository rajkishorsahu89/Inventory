namespace ERP.Platform.Staff;

// A real, credentialed platform-staff account — deliberately a separate table from
// Users (ERP.Platform.Users), not a role on it: a staff account has no
// OrganisationId at all (staff operate cross-tenant, see RequirePlatformStaffAttribute),
// so it can never be confused with, or accidentally scoped to, a customer org the
// way a shared table keyed by nullable OrganisationId would risk.
public class PlatformStaffUser
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private PlatformStaffUser()
    {
        // EF Core
    }

    public static PlatformStaffUser Create(Guid id, string email, string firstName, string lastName, string passwordHash)
        => new()
        {
            Id = id,
            Email = email.Trim().ToLowerInvariant(),
            FirstName = firstName,
            LastName = lastName,
            PasswordHash = passwordHash,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

    public void Deactivate() => IsActive = false;

    public void ChangePassword(string newPasswordHash) => PasswordHash = newPasswordHash;
}
