namespace ERP.Modules.HR.Domain.Surveys;

public interface ISurveyParticipantRepository
{
    Task<bool> HasResponded(Guid surveyId, Guid employeeId, CancellationToken cancellationToken);
    Task Add(SurveyParticipant participant, CancellationToken cancellationToken);
}
