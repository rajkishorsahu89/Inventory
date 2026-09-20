using MediatR;

namespace ERP.Modules.HR.Application.Assets.RetireAsset;

public record RetireAssetCommand(Guid AssetId) : IRequest;
