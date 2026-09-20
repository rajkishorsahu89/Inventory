using MediatR;

namespace ERP.Modules.HR.Application.Certifications.GetExpiringCertifications;

public class GetExpiringCertificationsQueryHandler : IRequestHandler<GetExpiringCertificationsQuery, IReadOnlyList<ExpiringCertificationDto>>
{
    private readonly ICertificationReadService _readService;

    public GetExpiringCertificationsQueryHandler(ICertificationReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<ExpiringCertificationDto>> Handle(GetExpiringCertificationsQuery request, CancellationToken cancellationToken)
        => _readService.GetExpiring(request.WithinDays, cancellationToken);
}
