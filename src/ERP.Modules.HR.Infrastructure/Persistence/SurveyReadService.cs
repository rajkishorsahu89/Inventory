using ERP.Modules.HR.Application.Surveys;
using ERP.Modules.HR.Domain.Surveys;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class SurveyReadService : ISurveyReadService
{
    private readonly HrDbContext _db;

    public SurveyReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SurveyDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Surveys
            .AsNoTracking()
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new SurveyDto(s.Id, s.Title, s.Description, s.Status.ToString(), s.CreatedAt, s.PublishedAt, s.ClosedAt))
            .ToListAsync(cancellationToken);

    public async Task<SurveyResultsDto?> GetResults(Guid surveyId, CancellationToken cancellationToken)
    {
        var survey = await _db.Surveys.AsNoTracking().SingleOrDefaultAsync(s => s.Id == surveyId, cancellationToken);
        if (survey is null) return null;

        // Scores are small in volume per survey — aggregated in memory rather
        // than as a SQL AVG/GROUP BY, so the NPS bucketing logic lives in one
        // readable place instead of split between a query and C#.
        var scores = await _db.SurveyResponses
            .AsNoTracking()
            .Where(r => r.SurveyId == surveyId)
            .Select(r => new { r.Score, r.Comment })
            .ToListAsync(cancellationToken);

        var responseCount = scores.Count;
        var averageScore = responseCount == 0 ? 0 : scores.Average(s => s.Score);
        var promoters = scores.Count(s => s.Score >= 9);
        var passives = scores.Count(s => s.Score is 7 or 8);
        var detractors = scores.Count(s => s.Score <= 6);
        var nps = responseCount == 0 ? 0 : (promoters - detractors) / (double)responseCount * 100;
        var comments = scores.Where(s => s.Comment is not null).Select(s => s.Comment!).ToList();

        return new SurveyResultsDto(survey.Id, survey.Title, responseCount, averageScore, promoters, passives, detractors, nps, comments);
    }

    public async Task<IReadOnlyList<SurveyDto>> GetActiveForEmployee(Guid employeeId, CancellationToken cancellationToken)
    {
        var respondedSurveyIds = await _db.SurveyParticipants
            .AsNoTracking()
            .Where(p => p.EmployeeId == employeeId)
            .Select(p => p.SurveyId)
            .ToListAsync(cancellationToken);

        return await _db.Surveys
            .AsNoTracking()
            .Where(s => s.Status == SurveyStatus.Published && !respondedSurveyIds.Contains(s.Id))
            .OrderByDescending(s => s.PublishedAt)
            .Select(s => new SurveyDto(s.Id, s.Title, s.Description, s.Status.ToString(), s.CreatedAt, s.PublishedAt, s.ClosedAt))
            .ToListAsync(cancellationToken);
    }
}
