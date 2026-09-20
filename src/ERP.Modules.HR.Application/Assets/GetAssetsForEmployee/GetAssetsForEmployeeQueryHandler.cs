using MediatR;

namespace ERP.Modules.HR.Application.Assets.GetAssetsForEmployee;

public class GetAssetsForEmployeeQueryHandler : IRequestHandler<GetAssetsForEmployeeQuery, IReadOnlyList<AssetDto>>
{
    private readonly IAssetReadService _readService;

    public GetAssetsForEmployeeQueryHandler(IAssetReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<AssetDto>> Handle(GetAssetsForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
