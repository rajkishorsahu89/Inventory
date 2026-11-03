using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.GetActiveProofUploadWindow;

public record GetActiveProofUploadWindowQuery(int FinancialYearStartYear) : IRequest<ProofUploadWindowDto?>;
