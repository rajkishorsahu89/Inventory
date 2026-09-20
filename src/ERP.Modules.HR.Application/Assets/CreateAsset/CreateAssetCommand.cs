using MediatR;

namespace ERP.Modules.HR.Application.Assets.CreateAsset;

public record CreateAssetCommand(
    string AssetTag, string Name, string Category, string? SerialNumber, string Condition) : IRequest<Guid>;
