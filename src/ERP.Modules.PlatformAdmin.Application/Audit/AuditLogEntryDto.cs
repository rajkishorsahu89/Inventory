namespace ERP.Modules.PlatformAdmin.Application.Audit;

public record AuditLogEntryDto(
    Guid Id,
    Guid PlatformUserId,
    string Action,
    Guid? TargetOrganisationId,
    string? TargetOrganisationName,
    string Details,
    DateTime OccurredAt);
