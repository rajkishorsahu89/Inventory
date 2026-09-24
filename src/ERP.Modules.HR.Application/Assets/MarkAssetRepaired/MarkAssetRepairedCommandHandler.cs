using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Assets;
using MediatR;

namespace ERP.Modules.HR.Application.Assets.MarkAssetRepaired;

public class MarkAssetRepairedCommandHandler : IRequestHandler<MarkAssetRepairedCommand>
{
    private readonly IAssetRepository _assetRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MarkAssetRepairedCommandHandler(IAssetRepository assetRepository, IUnitOfWork unitOfWork)
    {
        _assetRepository = assetRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(MarkAssetRepairedCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assetRepository.GetById(request.AssetId, cancellationToken)
            ?? throw new DomainException("Asset not found.");

        asset.MarkRepaired();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
