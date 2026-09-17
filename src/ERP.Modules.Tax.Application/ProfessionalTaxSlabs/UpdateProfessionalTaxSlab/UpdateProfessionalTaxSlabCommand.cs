using MediatR;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.UpdateProfessionalTaxSlab;

public record UpdateProfessionalTaxSlabCommand(Guid ProfessionalTaxSlabId, decimal MinIncome, decimal? MaxIncome, decimal Amount) : IRequest;
