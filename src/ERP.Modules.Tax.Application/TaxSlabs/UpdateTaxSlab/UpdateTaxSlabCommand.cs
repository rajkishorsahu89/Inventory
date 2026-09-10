using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.UpdateTaxSlab;

public record UpdateTaxSlabCommand(Guid TaxSlabId, decimal MinIncome, decimal? MaxIncome, decimal Rate) : IRequest;
