namespace ERP.Modules.HR.Domain.Surveys;

public interface ISurveyRepository
{
    Task<Survey?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Survey survey, CancellationToken cancellationToken);
}
