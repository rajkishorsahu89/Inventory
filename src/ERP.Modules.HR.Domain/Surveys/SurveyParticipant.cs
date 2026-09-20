using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Surveys;

// Records only that this employee has responded to this survey — never what they
// said (see SurveyResponse). Exists solely to stop a second submission; it's the
// one place EmployeeId and SurveyId meet, and it stops there.
public class SurveyParticipant : Entity
{
    public Guid SurveyId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public DateTimeOffset RespondedAt { get; private set; }

    private SurveyParticipant()
    {
        // EF Core
    }

    public static SurveyParticipant Record(Guid tenantId, Guid surveyId, Guid employeeId)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SurveyId = surveyId,
            EmployeeId = employeeId,
            RespondedAt = DateTimeOffset.UtcNow
        };
}
