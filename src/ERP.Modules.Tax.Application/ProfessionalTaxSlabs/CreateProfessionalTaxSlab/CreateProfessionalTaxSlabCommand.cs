using MediatR;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.CreateProfessionalTaxSlab;

public record CreateProfessionalTaxSlabCommand(string State, decimal MinIncome, decimal? MaxIncome, decimal Amount) : IRequest<Guid>;
