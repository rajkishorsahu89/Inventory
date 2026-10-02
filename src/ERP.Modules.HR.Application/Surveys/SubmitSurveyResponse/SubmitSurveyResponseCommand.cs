using MediatR;

namespace ERP.Modules.HR.Application.Surveys.SubmitSurveyResponse;

public record SurveyAnswerItem(Guid QuestionId, int Score);

public record SubmitSurveyResponseCommand(
    Guid SurveyId,
    Guid EmployeeId,
    // Multi-question: one answer per SurveyQuestion. Null or empty → use legacy Score.
    IReadOnlyList<SurveyAnswerItem>? Answers,
    // Legacy single-question score — used when Answers is null/empty.
    int? Score,
    string? Comment) : IRequest;
