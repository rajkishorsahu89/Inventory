using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.GetPlatformStats;

public record GetPlatformStatsQuery : IRequest<PlatformStatsDto>;
