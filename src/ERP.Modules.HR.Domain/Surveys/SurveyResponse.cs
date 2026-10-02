using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Surveys;

// Deliberately carries no EmployeeId or UserId — anonymous by design. Who has
// responded is tracked separately by SurveyParticipant, a structurally distinct
// entity with no foreign key to this one, so no query anywhere in the codebase
// can ever join "who responded" to "what they said."
public class SurveyResponse : Entity
{
    public Guid SurveyId { get; private set; }
    // Null for legacy single-question surveys; set to the SurveyQuestion.Id for
    // multi-question surveys so results can be aggregated per question.
    public Guid? QuestionId { get; private set; }
    public int Score { get; private set; }
    public string? Comment { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }

    private SurveyResponse()
    {
        // EF Core
    }

    public static SurveyResponse Submit(Guid tenantId, Guid surveyId, int score, string? comment, Guid? questionId = null)
    {
        if (score < 0 || score > 10)
            throw new DomainException("Score must be between 0 and 10.");

        return new SurveyResponse
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SurveyId = surveyId,
            QuestionId = questionId,
            Score = score,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            SubmittedAt = DateTimeOffset.UtcNow
        };
    }
}
