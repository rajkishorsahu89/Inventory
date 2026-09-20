using ERP.Modules.HR.Domain.Surveys;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class SurveyResponseRepository : ISurveyResponseRepository
{
    private readonly HrDbContext _db;

    public SurveyResponseRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(SurveyResponse response, CancellationToken cancellationToken)
    {
        _db.SurveyResponses.Add(response);
        return Task.CompletedTask;
    }
}
