using MediatR;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.GetProfessionalTaxSlabs;

public record GetProfessionalTaxSlabsQuery(string? State) : IRequest<IReadOnlyList<ProfessionalTaxSlabDto>>;
