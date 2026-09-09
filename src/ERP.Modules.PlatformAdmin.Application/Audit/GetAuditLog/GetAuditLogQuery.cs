using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Audit.GetAuditLog;

public record GetAuditLogQuery(int Take = 100) : IRequest<IReadOnlyList<AuditLogEntryDto>>;
