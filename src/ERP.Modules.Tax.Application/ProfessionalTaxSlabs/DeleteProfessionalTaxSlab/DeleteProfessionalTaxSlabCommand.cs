using MediatR;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.DeleteProfessionalTaxSlab;

public record DeleteProfessionalTaxSlabCommand(Guid ProfessionalTaxSlabId) : IRequest;
