using ERP.Modules.Benefits.Application.EsiProfiles.GetEsiProfile;
using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.GetAllEsiProfiles;

public class GetAllEsiProfilesQueryHandler : IRequestHandler<GetAllEsiProfilesQuery, IReadOnlyList<EsiProfileDto>>
{
    private readonly IEsiProfileReadService _esiProfileReadService;

    public GetAllEsiProfilesQueryHandler(IEsiProfileReadService esiProfileReadService)
    {
        _esiProfileReadService = esiProfileReadService;
    }

    public Task<IReadOnlyList<EsiProfileDto>> Handle(GetAllEsiProfilesQuery request, CancellationToken cancellationToken)
        => _esiProfileReadService.GetAll(cancellationToken);
}
