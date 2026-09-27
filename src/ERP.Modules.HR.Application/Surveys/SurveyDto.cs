namespace ERP.Modules.HR.Application.Surveys;

public record SurveyDto(
    Guid Id, string Title, string? Description, string Status, DateTimeOffset CreatedAt,
    DateTimeOffset? PublishedAt, DateTimeOffset? ClosedAt, string? Question,
    Guid? DepartmentId, string? DepartmentName, Guid? BranchId, string? BranchName, DateOnly? ScheduledCloseDate);

public record SurveyResultsDto(
    Guid SurveyId,
    string Title,
    int ResponseCount,
    double AverageScore,
    int PromoterCount,
    int PassiveCount,
    int DetractorCount,
    double NpsScore,
    IReadOnlyList<string> Comments);
