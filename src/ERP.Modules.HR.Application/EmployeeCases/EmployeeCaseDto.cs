namespace ERP.Modules.HR.Application.EmployeeCases;

public record EmployeeCaseDto(
    Guid Id,
    Guid EmployeeId,
    string Type,
    string Description,
    string? RelatedParty,
    Guid RaisedByUserId,
    string Status,
    string? ResolutionNotes,
    Guid? ResolvedByUserId,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset CreatedAt);
