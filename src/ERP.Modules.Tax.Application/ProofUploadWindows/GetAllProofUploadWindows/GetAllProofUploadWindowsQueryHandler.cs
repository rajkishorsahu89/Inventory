using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.GetAllProofUploadWindows;

public class GetAllProofUploadWindowsQueryHandler : IRequestHandler<GetAllProofUploadWindowsQuery, IReadOnlyList<ProofUploadWindowDto>>
{
    private readonly IProofUploadWindowReadService _readService;

    public GetAllProofUploadWindowsQueryHandler(IProofUploadWindowReadService readService)
        => _readService = readService;

    public Task<IReadOnlyList<ProofUploadWindowDto>> Handle(GetAllProofUploadWindowsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
