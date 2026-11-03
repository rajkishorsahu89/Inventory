using ERP.Modules.Tax.Application.TaxDeclarationWindows;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.GetActiveWindow;

public record GetActiveWindowQuery(int FinancialYearStartYear) : IRequest<TaxDeclarationWindowDto?>;
