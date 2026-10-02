using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.GetAllDeclarations;

public record GetAllDeclarationsQuery : IRequest<IReadOnlyList<EmployeeTaxDeclarationDto>>;
