namespace ERP.Platform.Staff;

// One-time MFA recovery codes for a platform staff account, mirroring
// ERP.Platform.Users.MfaBackupCode — see that type's comment for why these exist.
public class PlatformStaffMfaBackupCode
{
    public Guid Id { get; private set; }
    public Guid StaffUserId { get; private set; }
    public string CodeHash { get; private set; } = null!;
    public bool Used { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UsedAt { get; private set; }

    private PlatformStaffMfaBackupCode()
    {
        // EF Core
    }

    public static PlatformStaffMfaBackupCode Create(Guid staffUserId, string codeHash)
        => new()
        {
            Id = Guid.NewGuid(),
            StaffUserId = staffUserId,
            CodeHash = codeHash,
            Used = false,
            CreatedAt = DateTime.UtcNow
        };

    public void MarkUsed()
    {
        Used = true;
        UsedAt = DateTime.UtcNow;
    }
}
