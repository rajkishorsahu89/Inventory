using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.ApproveProofSubmission;

public record ApproveProofSubmissionCommand(Guid EmployeeId, int FinancialYearStartYear) : IRequest;
