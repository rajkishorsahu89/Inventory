using MediatR;

namespace ERP.Modules.HR.Application.Assets.ReturnAsset;

public record ReturnAssetCommand(Guid AssetId, string ConditionOnReturn) : IRequest;
