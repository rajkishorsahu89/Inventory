namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public record InterviewDto(
    Guid Id,
    Guid JobApplicationId,
    Guid InterviewerEmployeeId,
    string InterviewerName,
    DateTimeOffset ScheduledAt,
    string? RoundLabel,
    string? Notes,
    int? Rating,
    int? TechnicalRating,
    int? CommunicationRating,
    int? ProblemSolvingRating,
    int? CultureFitRating,
    string? Feedback,
    DateTimeOffset? FeedbackSubmittedAt);
