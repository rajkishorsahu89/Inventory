using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Assets;
using MediatR;

namespace ERP.Modules.HR.Application.Assets.RetireAsset;

public class RetireAssetCommandHandler : IRequestHandler<RetireAssetCommand>
{
    private readonly IAssetRepository _assetRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RetireAssetCommandHandler(IAssetRepository assetRepository, IUnitOfWork unitOfWork)
    {
        _assetRepository = assetRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RetireAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assetRepository.GetById(request.AssetId, cancellationToken)
            ?? throw new DomainException("Asset not found.");

        asset.Retire();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
