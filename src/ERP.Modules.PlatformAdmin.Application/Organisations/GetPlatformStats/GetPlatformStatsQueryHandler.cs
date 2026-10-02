using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.GetPlatformStats;

public class GetPlatformStatsQueryHandler : IRequestHandler<GetPlatformStatsQuery, PlatformStatsDto>
{
    private readonly IOrganisationAdminReadService _readService;

    public GetPlatformStatsQueryHandler(IOrganisationAdminReadService readService)
    {
        _readService = readService;
    }

    public Task<PlatformStatsDto> Handle(GetPlatformStatsQuery request, CancellationToken cancellationToken)
        => _readService.GetPlatformStats(cancellationToken);
}
