using ERP.Modules.HR.Domain.Surveys;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class SurveyQuestionRepository : ISurveyQuestionRepository
{
    private readonly HrDbContext _db;

    public SurveyQuestionRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(SurveyQuestion question, CancellationToken cancellationToken)
    {
        _db.SurveyQuestions.Add(question);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<SurveyQuestion>> GetBySurveyId(Guid surveyId, CancellationToken cancellationToken)
        => await _db.SurveyQuestions
            .AsNoTracking()
            .Where(q => q.SurveyId == surveyId)
            .OrderBy(q => q.Order)
            .ToListAsync(cancellationToken);
}
