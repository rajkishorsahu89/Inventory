namespace ERP.Modules.PlatformAdmin.Application.Audit;

public interface IPlatformAuditReadService
{
    Task<IReadOnlyList<AuditLogEntryDto>> GetRecent(int take, CancellationToken cancellationToken);
}
