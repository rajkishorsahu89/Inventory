using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Recruitment;

// A magic-link sign-in token for the candidate portal — mirrors
// ERP.Platform.Users.PasswordResetToken exactly (single-use, short-lived, only the
// SHA-256 hash ever persisted; the raw token lives only in the emailed link and the
// verify request that redeems it). Kept as its own entity here rather than reused
// from ERP.Platform because Candidate itself lives in this module's tenant-scoped
// DbContext, not the platform's.
public class CandidateLoginToken : Entity
{
    public Guid CandidateId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiresAt { get; private set; }
    public bool Used { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private CandidateLoginToken()
    {
        // EF Core
    }

    public static CandidateLoginToken Create(Guid tenantId, Guid candidateId, string tokenHash, TimeSpan validFor)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CandidateId = candidateId,
            TokenHash = tokenHash,
            ExpiresAt = DateTimeOffset.UtcNow.Add(validFor),
            Used = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

    public bool IsValid() => !Used && ExpiresAt > DateTimeOffset.UtcNow;

    public void MarkUsed() => Used = true;
}
