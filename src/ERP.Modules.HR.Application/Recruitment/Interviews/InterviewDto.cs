namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public record InterviewDto(
    Guid Id,
    Guid JobApplicationId,
    Guid InterviewerEmployeeId,
    string InterviewerName,
    DateTimeOffset ScheduledAt,
    string? Notes,
    int? Rating,
    string? Feedback,
    DateTimeOffset? FeedbackSubmittedAt);
