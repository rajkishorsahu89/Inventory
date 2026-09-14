using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.GetPendingDeclarations;

public record GetPendingDeclarationsQuery : IRequest<IReadOnlyList<EmployeeTaxDeclarationDto>>;
