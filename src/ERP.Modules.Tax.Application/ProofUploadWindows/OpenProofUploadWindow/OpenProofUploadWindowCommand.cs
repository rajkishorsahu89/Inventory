using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.OpenProofUploadWindow;

public record OpenProofUploadWindowCommand(int FinancialYearStartYear, Guid OpenedByUserId, DateTime StartsAt, DateTime EndsAt) : IRequest<Guid>;
