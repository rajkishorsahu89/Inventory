namespace ERP.Modules.HR.Application.Performance.Goals;

public record GoalDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string Title,
    string? Description,
    DateOnly? DueDate,
    string Status,
    int ProgressPercent,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
