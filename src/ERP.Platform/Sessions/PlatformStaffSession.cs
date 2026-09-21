namespace ERP.Platform.Sessions;

// A row per issued AdminAuth token, mirroring UserSession — deliberately its own
// entity/table rather than reusing UserSession with a nullable TenantId, same
// "separate table, never confusable with a customer-org row" shape as
// PlatformStaffUser vs. Users. Originally, AdminAuth/CandidateAuth sessions were
// both left untracked on the reasoning that they were "smaller-blast-radius"
// audiences (see git history on UserSession.cs) — that held for CandidateAuth
// (a candidate can only ever see their own application), but not for staff:
// platform staff act cross-tenant, so a stolen/leaked staff token is a strictly
// bigger blast radius than one compromised customer-org session, not a smaller
// one. This closes that gap for AdminAuth; CandidateAuth remains untracked.
public class PlatformStaffSession
{
    public Guid Id { get; private set; }
    public Guid StaffUserId { get; private set; }
    public string? DeviceLabel { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime LastSeenAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    private PlatformStaffSession()
    {
        // EF Core
    }

    public static PlatformStaffSession Create(Guid staffUserId, string? deviceLabel, string? ipAddress, DateTime expiresAt)
    {
        var now = DateTime.UtcNow;
        return new PlatformStaffSession
        {
            Id = Guid.NewGuid(),
            StaffUserId = staffUserId,
            DeviceLabel = deviceLabel,
            IpAddress = ipAddress,
            CreatedAt = now,
            LastSeenAt = now,
            ExpiresAt = expiresAt,
        };
    }

    public bool IsActive => RevokedAt is null && ExpiresAt > DateTime.UtcNow;

    public void Revoke() => RevokedAt = DateTime.UtcNow;
}
