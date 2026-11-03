using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.AutoSubmitDraftDeclarations;

public record AutoSubmitDraftDeclarationsCommand(int FinancialYearStartYear) : IRequest<int>;
