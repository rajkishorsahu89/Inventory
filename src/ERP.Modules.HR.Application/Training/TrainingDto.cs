namespace ERP.Modules.HR.Application.Training;

public record TrainingDto(
    Guid Id,
    string Title,
    string? Description,
    string? Category,
    int? DurationHours,
    string Status,
    DateOnly? ScheduledDate,
    DateTimeOffset CreatedAt,
    int EnrollmentCount,
    int CompletedCount);

public record EnrollmentDto(
    Guid Id,
    Guid TrainingId,
    string TrainingTitle,
    string? TrainingCategory,
    int? DurationHours,
    Guid EmployeeId,
    string EmployeeName,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? CompletedAt,
    int? Score,
    string? Notes);
