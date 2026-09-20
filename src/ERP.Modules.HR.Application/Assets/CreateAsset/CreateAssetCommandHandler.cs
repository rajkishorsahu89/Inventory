using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Assets;
using MediatR;

namespace ERP.Modules.HR.Application.Assets.CreateAsset;

public class CreateAssetCommandHandler : IRequestHandler<CreateAssetCommand, Guid>
{
    private readonly IAssetRepository _assetRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateAssetCommandHandler(IAssetRepository assetRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _assetRepository = assetRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateAssetCommand request, CancellationToken cancellationToken)
    {
        if (await _assetRepository.ExistsWithAssetTag(request.AssetTag, cancellationToken))
            throw new DomainException("An asset with this tag already exists.");

        var category = Enum.Parse<AssetCategory>(request.Category, ignoreCase: true);
        var condition = Enum.Parse<AssetCondition>(request.Condition, ignoreCase: true);

        var asset = Asset.Create(_tenantContext.TenantId, request.AssetTag, request.Name, category, request.SerialNumber, condition);

        await _assetRepository.Add(asset, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return asset.Id;
    }
}
