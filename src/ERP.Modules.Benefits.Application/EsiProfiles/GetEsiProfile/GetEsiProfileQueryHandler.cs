using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.GetEsiProfile;

public class GetEsiProfileQueryHandler : IRequestHandler<GetEsiProfileQuery, EsiProfileDto?>
{
    private readonly IEsiProfileReadService _readService;

    public GetEsiProfileQueryHandler(IEsiProfileReadService readService)
    {
        _readService = readService;
    }

    public Task<EsiProfileDto?> Handle(GetEsiProfileQuery request, CancellationToken cancellationToken)
        => _readService.GetByEmployeeId(request.EmployeeId, cancellationToken);
}
