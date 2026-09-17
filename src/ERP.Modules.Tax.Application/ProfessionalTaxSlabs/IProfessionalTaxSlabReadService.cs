namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs;

public interface IProfessionalTaxSlabReadService
{
    // state null = every slab across every state this tenant has set up (the admin
    // management page's default view).
    Task<IReadOnlyList<ProfessionalTaxSlabDto>> Get(string? state, CancellationToken cancellationToken);
}
