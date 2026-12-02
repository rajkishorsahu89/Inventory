using ERP.BuildingBlocks.Domain;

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

    // Set only for a login created with a system-generated password (HR's
    // "invite on create employee" flow — see EmployeeInvitedEventHandler); Team's
    // own Invite flow has an admin type the password in and never sets this.
    // Cleared the moment the password actually changes, by whatever path.
    // PasswordChangeEnforcementFilter blocks everything else until then.
    public bool MustChangePassword { get; private set; }

    // Local TOTP (RFC 6238) second factor — MfaSecret is set as soon as enrollment
    // starts (BeginMfaEnrollment) but MfaEnabled only flips true once the user
    // proves they actually captured it by submitting one valid code
    // (ConfirmMfaEnrollment); login only demands a code once MfaEnabled is true, so
    // an abandoned enrollment never locks anyone out.
    public string? MfaSecret { get; private set; }
    public bool MfaEnabled { get; private set; }

    // Account-level lockout, complementing the per-IP rate limit on /api/login
    // (Program.cs's "AuthEndpoints" policy) — this catches an attacker spreading
    // guesses across many IPs against one account, which a per-IP limit alone can't.
    public int FailedLoginAttempts { get; private set; }
    public DateTime? LockedUntil { get; private set; }

    private const int MaxFailedLoginAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private User()
    {
        // EF Core
    }

    public static User Create(
        Guid id, Guid organisationId, string email, string firstName, string lastName, string passwordHash, bool mustChangePassword = false)
        => new()
        {
            Id = id,
            OrganisationId = organisationId,
            Email = email.Trim().ToLowerInvariant(),
            FirstName = firstName,
            LastName = lastName,
            PasswordHash = passwordHash,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            MustChangePassword = mustChangePassword
        };

    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;

    public void ChangePassword(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
        MustChangePassword = false;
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

    // Comma-separated list of Branch GUIDs this user is allowed to see. Null means
    // no restriction (the user sees all branches). Used by HR query handlers to scope
    // employee/attendance/leave results to the user's assigned branches only.
    public string? AllowedBranchIds { get; private set; }

    public void SetBranchScope(IEnumerable<Guid>? branchIds)
    {
        var ids = branchIds?.ToList();
        AllowedBranchIds = (ids is null || ids.Count == 0)
            ? null
            : string.Join(',', ids.Select(id => id.ToString()));
    }

    public IReadOnlyList<Guid> GetAllowedBranchIds()
        => string.IsNullOrWhiteSpace(AllowedBranchIds)
            ? []
            : AllowedBranchIds
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Guid.TryParse(s, out var g) ? g : (Guid?)null)
                .OfType<Guid>()
                .ToList()
                .AsReadOnly();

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
}
