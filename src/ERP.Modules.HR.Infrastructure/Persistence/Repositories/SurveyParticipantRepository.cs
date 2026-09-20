using ERP.Modules.HR.Domain.Surveys;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class SurveyParticipantRepository : ISurveyParticipantRepository
{
    private readonly HrDbContext _db;

    public SurveyParticipantRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<bool> HasResponded(Guid surveyId, Guid employeeId, CancellationToken cancellationToken)
        => _db.SurveyParticipants.AnyAsync(p => p.SurveyId == surveyId && p.EmployeeId == employeeId, cancellationToken);

    public Task Add(SurveyParticipant participant, CancellationToken cancellationToken)
    {
        _db.SurveyParticipants.Add(participant);
        return Task.CompletedTask;
    }
}
