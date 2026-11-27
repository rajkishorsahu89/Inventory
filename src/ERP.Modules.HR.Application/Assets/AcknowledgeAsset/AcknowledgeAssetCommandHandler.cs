using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Assets;
using MediatR;

namespace ERP.Modules.HR.Application.Assets.AcknowledgeAsset;

public class AcknowledgeAssetCommandHandler : IRequestHandler<AcknowledgeAssetCommand>
{
    private readonly IAssetRepository _repo;

    public AcknowledgeAssetCommandHandler(IAssetRepository repo)
    {
        _repo = repo;
    }

    public async Task Handle(AcknowledgeAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _repo.GetById(request.AssetId, cancellationToken)
            ?? throw new DomainException("Asset not found.");

        asset.Acknowledge(request.EmployeeId);
    }
}
