using MediatR;

namespace ERP.Modules.HR.Application.Assets.GetAssets;

public class GetAssetsQueryHandler : IRequestHandler<GetAssetsQuery, IReadOnlyList<AssetDto>>
{
    private readonly IAssetReadService _readService;

    public GetAssetsQueryHandler(IAssetReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<AssetDto>> Handle(GetAssetsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
