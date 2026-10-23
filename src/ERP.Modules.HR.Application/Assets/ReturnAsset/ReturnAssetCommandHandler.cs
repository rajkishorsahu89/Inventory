using ERP.BuildingBlocks.Domain;
using ERP.Modules.Assets.Application;
using ERP.Modules.HR.Domain.Assets;
using MediatR;

namespace ERP.Modules.HR.Application.Assets.ReturnAsset;

public class ReturnAssetCommandHandler : IRequestHandler<ReturnAssetCommand>
{
    private readonly IAssetRepository _assetRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAssetService _fixedAssetService;

    public ReturnAssetCommandHandler(IAssetRepository assetRepository, IUnitOfWork unitOfWork, IAssetService fixedAssetService)
    {
        _assetRepository = assetRepository;
        _unitOfWork = unitOfWork;
        _fixedAssetService = fixedAssetService;
    }

    public async Task Handle(ReturnAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assetRepository.GetById(request.AssetId, cancellationToken)
            ?? throw new DomainException("Asset not found.");

        var condition = Enum.Parse<AssetCondition>(request.ConditionOnReturn, ignoreCase: true);
        asset.Return(condition);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _fixedAssetService.SyncAssignment(asset.AssetTag, null, cancellationToken);
    }
}
