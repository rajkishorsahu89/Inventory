using ERP.Modules.Tax.Application.TaxDeclarationWindows;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.GetAllWindows;

public record GetAllWindowsQuery : IRequest<IReadOnlyList<TaxDeclarationWindowDto>>;
