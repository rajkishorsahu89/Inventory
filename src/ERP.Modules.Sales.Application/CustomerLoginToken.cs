using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

// Magic-link sign-in token for the customer portal — mirrors SupplierLoginToken
// exactly (single-use, short-lived, only the SHA-256 hash ever persisted).
public class CustomerLoginToken : Entity
{
    public Guid CustomerId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiresAt { get; private set; }
    public bool Used { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private CustomerLoginToken() { }

    public static CustomerLoginToken Create(Guid tenantId, Guid customerId, string tokenHash, TimeSpan validFor)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            TokenHash = tokenHash,
            ExpiresAt = DateTimeOffset.UtcNow.Add(validFor),
            Used = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

    public bool IsValid() => !Used && ExpiresAt > DateTimeOffset.UtcNow;
    public void MarkUsed() => Used = true;
}
