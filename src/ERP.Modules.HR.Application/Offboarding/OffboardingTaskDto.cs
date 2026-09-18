namespace ERP.Modules.HR.Application.Offboarding;

public record OffboardingTaskDto(
    Guid Id,
    Guid EmployeeId,
    string Title,
    string Category,
    string Status,
    DateOnly? DueDate,
    DateTimeOffset? CompletedAt,
    DateTimeOffset CreatedAt);
