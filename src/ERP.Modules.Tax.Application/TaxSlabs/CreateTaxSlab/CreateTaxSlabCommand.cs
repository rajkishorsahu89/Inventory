using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.CreateTaxSlab;

public record CreateTaxSlabCommand(decimal MinIncome, decimal? MaxIncome, decimal Rate) : IRequest<Guid>;
