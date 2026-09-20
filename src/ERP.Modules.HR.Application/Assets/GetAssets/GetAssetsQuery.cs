using MediatR;

namespace ERP.Modules.HR.Application.Assets.GetAssets;

public record GetAssetsQuery : IRequest<IReadOnlyList<AssetDto>>;
