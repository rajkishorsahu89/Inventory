using MediatR;

namespace ERP.Modules.HR.Application.Assets.GetAssetsForEmployee;

public record GetAssetsForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<AssetDto>>;
