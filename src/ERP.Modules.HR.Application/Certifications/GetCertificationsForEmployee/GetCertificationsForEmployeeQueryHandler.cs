using MediatR;

namespace ERP.Modules.HR.Application.Certifications.GetCertificationsForEmployee;

public class GetCertificationsForEmployeeQueryHandler : IRequestHandler<GetCertificationsForEmployeeQuery, IReadOnlyList<CertificationDto>>
{
    private readonly ICertificationReadService _readService;

    public GetCertificationsForEmployeeQueryHandler(ICertificationReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<CertificationDto>> Handle(GetCertificationsForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
