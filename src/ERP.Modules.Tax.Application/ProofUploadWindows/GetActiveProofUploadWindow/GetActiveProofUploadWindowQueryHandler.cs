using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.GetActiveProofUploadWindow;

public class GetActiveProofUploadWindowQueryHandler : IRequestHandler<GetActiveProofUploadWindowQuery, ProofUploadWindowDto?>
{
    private readonly IProofUploadWindowReadService _readService;

    public GetActiveProofUploadWindowQueryHandler(IProofUploadWindowReadService readService)
        => _readService = readService;

    public Task<ProofUploadWindowDto?> Handle(GetActiveProofUploadWindowQuery request, CancellationToken cancellationToken)
        => _readService.GetActiveForFinancialYear(request.FinancialYearStartYear, cancellationToken);
}
