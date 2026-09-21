namespace ERP.Platform.Sessions;

// A row per issued access token for the default (customer-org) JWT scheme.
// AdminAuth now has its own equivalent, PlatformStaffSession (see that type's
// comment for why "AdminAuth doesn't need this" turned out to be backwards);
// CandidateAuth remains untracked — a candidate can only ever see their own
// application, a genuinely smaller blast radius. The token carries this row's Id
// as a "sid" claim (see JwtTokenIssuer callers), and the default scheme's
// OnTokenValidated event checks it on every request — the same "instant
// revocation needs a live DB check" tradeoff DeviceTokenAuthenticationHandler
// already makes for biometric devices, just applied here instead of a JWT's usual
// fully-stateless validation.
public class UserSession
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public string? DeviceLabel { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime LastSeenAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    private UserSession()
    {
        // EF Core
    }

    public static UserSession Create(Guid tenantId, Guid userId, string? deviceLabel, string? ipAddress, DateTime expiresAt)
    {
        var now = DateTime.UtcNow;
        return new UserSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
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
