namespace ERP.Modules.HR.Application.Surveys;

public record SurveyQuestionDto(Guid Id, string Text, int Order);

public record SurveyDto(
    Guid Id, string Title, string? Description, string Status, DateTimeOffset CreatedAt,
    DateTimeOffset? PublishedAt, DateTimeOffset? ClosedAt, string? Question,
    Guid? DepartmentId, string? DepartmentName, Guid? BranchId, string? BranchName, DateOnly? ScheduledCloseDate,
    IReadOnlyList<SurveyQuestionDto> Questions);

public record SurveyQuestionResultDto(
    Guid QuestionId, string Text,
    int ResponseCount, double AverageScore,
    int PromoterCount, int PassiveCount, int DetractorCount, double NpsScore,
    IReadOnlyList<int> ScoreDistribution);

public record SurveyResultsDto(
    Guid SurveyId,
    string Title,
    int ResponseCount,
    double AverageScore,
    int PromoterCount,
    int PassiveCount,
    int DetractorCount,
    double NpsScore,
    IReadOnlyList<string> Comments,
    IReadOnlyList<SurveyQuestionResultDto> QuestionResults,
    IReadOnlyList<int> ScoreDistribution);
