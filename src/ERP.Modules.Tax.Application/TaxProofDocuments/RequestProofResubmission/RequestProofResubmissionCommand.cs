using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.RequestProofResubmission;

public record RequestProofResubmissionCommand(Guid EmployeeId, int FinancialYearStartYear, string? Notes) : IRequest;
