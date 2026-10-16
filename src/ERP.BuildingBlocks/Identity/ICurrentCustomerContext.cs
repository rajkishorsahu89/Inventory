namespace ERP.BuildingBlocks.Identity;

// Resolved per-request from a CustomerAuth-scheme JWT's "customer_id" claim,
// mirroring ICurrentSupplierContext — a customer is not a platform User and
// carries no RolePermissions row; the scheme boundary enforces isolation.
public interface ICurrentCustomerContext
{
    Guid CustomerId { get; }
}
