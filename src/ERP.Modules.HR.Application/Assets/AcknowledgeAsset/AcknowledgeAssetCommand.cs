using MediatR;

namespace ERP.Modules.HR.Application.Assets.AcknowledgeAsset;

public record AcknowledgeAssetCommand(Guid AssetId, Guid EmployeeId) : IRequest;
