namespace ERP.Modules.HR.Application.Surveys;

public interface ISurveyReadService
{
    Task<IReadOnlyList<SurveyDto>> GetAll(CancellationToken cancellationToken);
    Task<SurveyResultsDto?> GetResults(Guid surveyId, CancellationToken cancellationToken);

    // Published surveys this employee hasn't yet responded to — for the ESS
    // "surveys to complete" list.
    Task<IReadOnlyList<SurveyDto>> GetActiveForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
