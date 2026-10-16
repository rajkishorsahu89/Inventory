namespace ERP.BuildingBlocks.Identity;

// Resolved per-request from a SupplierAuth-scheme JWT's "supplier_id" claim,
// mirroring ICurrentCandidateContext — a supplier is not a platform User and
// carries no RolePermissions row; the scheme boundary is what enforces isolation.
public interface ICurrentSupplierContext
{
    Guid SupplierId { get; }
}
