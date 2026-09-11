namespace ERP.Modules.HR.Application.Onboarding;

public record OnboardingTaskDto(
    Guid Id,
    Guid EmployeeId,
    string Title,
    string Category,
    string Status,
    DateOnly? DueDate,
    DateTimeOffset? CompletedAt,
    DateTimeOffset CreatedAt);
