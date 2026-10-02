namespace ERP.Modules.HR.Domain.Surveys;

public interface ISurveyQuestionRepository
{
    Task Add(SurveyQuestion question, CancellationToken cancellationToken);
    Task<IReadOnlyList<SurveyQuestion>> GetBySurveyId(Guid surveyId, CancellationToken cancellationToken);
}
