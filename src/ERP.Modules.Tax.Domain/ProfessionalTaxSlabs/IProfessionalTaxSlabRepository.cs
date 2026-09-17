namespace ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;

public interface IProfessionalTaxSlabRepository
{
    Task<ProfessionalTaxSlab?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProfessionalTaxSlab>> GetForTenant(Guid tenantId, string state, CancellationToken cancellationToken);

    Task Add(ProfessionalTaxSlab slab, CancellationToken cancellationToken);

    Task Remove(ProfessionalTaxSlab slab, CancellationToken cancellationToken);
}
