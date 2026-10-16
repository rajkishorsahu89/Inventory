using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

// Magic-link sign-in token for the supplier portal — mirrors CandidateLoginToken
// exactly (single-use, short-lived, only the SHA-256 hash ever persisted).
public class SupplierLoginToken : Entity
{
    public Guid SupplierId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiresAt { get; private set; }
    public bool Used { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private SupplierLoginToken() { }

    public static SupplierLoginToken Create(Guid tenantId, Guid supplierId, string tokenHash, TimeSpan validFor)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SupplierId = supplierId,
            TokenHash = tokenHash,
            ExpiresAt = DateTimeOffset.UtcNow.Add(validFor),
            Used = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

    public bool IsValid() => !Used && ExpiresAt > DateTimeOffset.UtcNow;
    public void MarkUsed() => Used = true;
}
