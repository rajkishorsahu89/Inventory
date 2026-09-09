namespace ERP.Modules.PlatformAdmin.Application.Audit;

public record AuditLogEntryDto(
    Guid Id,
    Guid PlatformUserId,
    string Action,
    Guid? TargetOrganisationId,
    string Details,
    DateTime OccurredAt);
