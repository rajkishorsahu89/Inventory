namespace ERP.Modules.HR.Application.Performance.Reviews;

public record ReviewDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    Guid ReviewerId,
    string ReviewerName,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    string Status,
    int? OverallRating,
    string? ManagerComments,
    string? EmployeeComments,
    int? SelfRating,
    string? SelfComments,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? AcknowledgedAt,
    DateTimeOffset? SelfAssessedAt,
    ReviewType ReviewType = ReviewType.ManagerReview);
