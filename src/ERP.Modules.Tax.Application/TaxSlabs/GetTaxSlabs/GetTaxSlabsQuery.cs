using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.GetTaxSlabs;

public record GetTaxSlabsQuery : IRequest<IReadOnlyList<TaxSlabDto>>;
