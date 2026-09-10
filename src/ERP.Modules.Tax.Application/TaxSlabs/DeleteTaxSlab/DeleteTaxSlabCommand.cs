using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.DeleteTaxSlab;

public record DeleteTaxSlabCommand(Guid TaxSlabId) : IRequest;
