using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.SaveProofDraft;

public record SaveProofDraftCommand(Guid EmployeeId, int FinancialYearStartYear) : IRequest;
