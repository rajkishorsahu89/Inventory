using ERP.Modules.HR.Domain.Surveys;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class SurveyRepository : ISurveyRepository
{
    private readonly HrDbContext _db;

    public SurveyRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Survey?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Surveys.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task Add(Survey survey, CancellationToken cancellationToken)
    {
        _db.Surveys.Add(survey);
        return Task.CompletedTask;
    }
}
