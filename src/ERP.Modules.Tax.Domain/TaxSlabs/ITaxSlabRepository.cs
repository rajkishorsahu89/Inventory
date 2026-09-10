namespace ERP.Modules.Tax.Domain.TaxSlabs;

public interface ITaxSlabRepository
{
    Task<TaxSlab?> GetById(Guid id, CancellationToken cancellationToken);

    // Used both by Create/Update's overlap validation and by TaxCalculationService
    // itself (Infrastructure) to compute progressive tax — same precedent as
    // Benefits' PfCalculationService depending directly on IEmployeePfProfileRepository
    // rather than a separate read service.
    Task<IReadOnlyList<TaxSlab>> GetAllForTenant(Guid tenantId, CancellationToken cancellationToken);

    Task Add(TaxSlab slab, CancellationToken cancellationToken);
    Task Remove(TaxSlab slab, CancellationToken cancellationToken);
}
