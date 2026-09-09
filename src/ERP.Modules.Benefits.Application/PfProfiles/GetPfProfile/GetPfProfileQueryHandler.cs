using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;

public class GetPfProfileQueryHandler : IRequestHandler<GetPfProfileQuery, PfProfileDto?>
{
    private readonly IPfProfileReadService _readService;

    public GetPfProfileQueryHandler(IPfProfileReadService readService)
    {
        _readService = readService;
    }

    public Task<PfProfileDto?> Handle(GetPfProfileQuery request, CancellationToken cancellationToken)
        => _readService.GetByEmployeeId(request.EmployeeId, cancellationToken);
}
