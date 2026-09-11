namespace ERP.Platform.Staff;

// Staff-side mirror of ERP.Platform.Users.PasswordResetToken — a separate table for
// the same reason PlatformStaffUsers is a separate table from Users (no
// OrganisationId, never confused with a customer-org row).
public class StaffPasswordResetToken
{
    public Guid Id { get; private set; }
    public Guid StaffUserId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTime ExpiresAt { get; private set; }
    public bool Used { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private StaffPasswordResetToken()
    {
        // EF Core
    }

    public static StaffPasswordResetToken Create(Guid staffUserId, string tokenHash, TimeSpan validFor)
        => new()
        {
            Id = Guid.NewGuid(),
            StaffUserId = staffUserId,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.Add(validFor),
            Used = false,
            CreatedAt = DateTime.UtcNow
        };

    public bool IsValid() => !Used && ExpiresAt > DateTime.UtcNow;

    public void MarkUsed() => Used = true;
}
