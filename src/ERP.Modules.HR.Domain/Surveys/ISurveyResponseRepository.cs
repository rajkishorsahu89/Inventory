namespace ERP.Modules.HR.Domain.Surveys;

public interface ISurveyResponseRepository
{
    Task Add(SurveyResponse response, CancellationToken cancellationToken);
}
