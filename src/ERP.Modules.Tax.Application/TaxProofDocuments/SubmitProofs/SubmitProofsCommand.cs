using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.SubmitProofs;

public record SubmitProofsCommand(Guid EmployeeId, int FinancialYearStartYear) : IRequest;
