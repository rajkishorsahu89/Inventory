namespace ERP.Modules.Tax.Domain.TaxSlabs;

public interface ITaxSlabRepository
{
    Task<TaxSlab?> GetById(Guid id, CancellationToken cancellationToken);

    // Used both by Create/Update's overlap validation (scoped to the candidate slab's
    // own FY+regime) and by TaxCalculationService itself (Infrastructure) to compute
    // progressive tax — same precedent as Benefits' PfCalculationService depending
    // directly on IEmployeePfProfileRepository rather than a separate read service.
    Task<IReadOnlyList<TaxSlab>> GetForTenant(Guid tenantId, int financialYearStartYear, TaxRegime regime, CancellationToken cancellationToken);

    Task Add(TaxSlab slab, CancellationToken cancellationToken);
    Task Remove(TaxSlab slab, CancellationToken cancellationToken);
}
