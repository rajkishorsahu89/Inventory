using ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;
using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.GetAllPfProfiles;

public class GetAllPfProfilesQueryHandler : IRequestHandler<GetAllPfProfilesQuery, IReadOnlyList<PfProfileDto>>
{
    private readonly IPfProfileReadService _pfProfileReadService;

    public GetAllPfProfilesQueryHandler(IPfProfileReadService pfProfileReadService)
    {
        _pfProfileReadService = pfProfileReadService;
    }

    public Task<IReadOnlyList<PfProfileDto>> Handle(GetAllPfProfilesQuery request, CancellationToken cancellationToken)
        => _pfProfileReadService.GetAll(cancellationToken);
}
