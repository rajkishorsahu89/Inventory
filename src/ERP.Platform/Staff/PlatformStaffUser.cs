using ERP.BuildingBlocks.Domain;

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
    public StaffRole Role { get; private set; }

    // Account-level lockout, mirroring ERP.Platform.Users.User — staff accounts are
    // at least as attractive a brute-force target as a customer-org one, arguably
    // more so given the cross-tenant access.
    public int FailedLoginAttempts { get; private set; }
    public DateTime? LockedUntil { get; private set; }

    // Local TOTP second factor, mirroring ERP.Platform.Users.User — see that
    // type's comment on the MfaSecret/MfaEnabled split (secret set on enrollment
    // start, Enabled only flips true once a real code is confirmed).
    public string? MfaSecret { get; private set; }
    public bool MfaEnabled { get; private set; }

    private const int MaxFailedLoginAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private PlatformStaffUser()
    {
        // EF Core
    }

    public static PlatformStaffUser Create(Guid id, string email, string firstName, string lastName, string passwordHash, StaffRole role)
        => new()
        {
            Id = id,
            Email = email.Trim().ToLowerInvariant(),
            FirstName = firstName,
            LastName = lastName,
            PasswordHash = passwordHash,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Role = role
        };

    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;

    public void ChangePassword(string newPasswordHash) => PasswordHash = newPasswordHash;

    public bool IsLockedOut() => LockedUntil is { } lockedUntil && lockedUntil > DateTime.UtcNow;

    public void RecordFailedLogin()
    {
        FailedLoginAttempts++;
        if (FailedLoginAttempts >= MaxFailedLoginAttempts)
            LockedUntil = DateTime.UtcNow.Add(LockoutDuration);
    }

    public void RecordSuccessfulLogin()
    {
        FailedLoginAttempts = 0;
        LockedUntil = null;
    }

    public void BeginMfaEnrollment(string secret)
    {
        MfaSecret = secret;
        MfaEnabled = false;
    }

    public void ConfirmMfaEnrollment()
    {
        if (MfaSecret is null)
            throw new DomainException("MFA enrollment has not been started.");

        MfaEnabled = true;
    }

    public void DisableMfa()
    {
        MfaSecret = null;
        MfaEnabled = false;
    }
}
