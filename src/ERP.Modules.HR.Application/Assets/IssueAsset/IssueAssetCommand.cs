using MediatR;

namespace ERP.Modules.HR.Application.Assets.IssueAsset;

public record IssueAssetCommand(Guid AssetId, Guid EmployeeId) : IRequest;
