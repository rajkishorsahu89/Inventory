using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Audit.GetAuditLog;

public class GetAuditLogQueryHandler : IRequestHandler<GetAuditLogQuery, IReadOnlyList<AuditLogEntryDto>>
{
    private readonly IPlatformAuditReadService _readService;

    public GetAuditLogQueryHandler(IPlatformAuditReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<AuditLogEntryDto>> Handle(GetAuditLogQuery request, CancellationToken cancellationToken)
        => _readService.GetRecent(request.Take, cancellationToken);
}
