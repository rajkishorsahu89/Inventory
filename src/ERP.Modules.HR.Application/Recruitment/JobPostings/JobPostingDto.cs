namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public record JobPostingDto(
    Guid Id,
    string Title,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid? DesignationId,
    string? DesignationName,
    string? Description,
    string EmploymentType,
    int PositionsCount,
    string Status,
    DateTimeOffset OpenedAt,
    DateTimeOffset? ClosedAt,
    int ApplicationCount);
