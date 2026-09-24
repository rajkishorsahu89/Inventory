using MediatR;

namespace ERP.Modules.HR.Application.Assets.MarkAssetRepaired;

public record MarkAssetRepairedCommand(Guid AssetId) : IRequest;
