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

    public Task<IReadOnlyList<SurveyDto>> GetAll(CancellationToken cancellationToken)
        => Project(_db.Surveys.AsNoTracking().OrderByDescending(s => s.CreatedAt), cancellationToken);

    public async Task<SurveyResultsDto?> GetResults(Guid surveyId, CancellationToken cancellationToken)
    {
        var survey = await _db.Surveys.AsNoTracking().SingleOrDefaultAsync(s => s.Id == surveyId, cancellationToken);
        if (survey is null) return null;

        var questions = await _db.SurveyQuestions
            .AsNoTracking()
            .Where(q => q.SurveyId == surveyId)
            .OrderBy(q => q.Order)
            .ToListAsync(cancellationToken);

        // Scores are small in volume per survey — aggregated in memory rather
        // than as a SQL AVG/GROUP BY, so the NPS bucketing logic lives in one
        // readable place instead of split between a query and C#.
        var responses = await _db.SurveyResponses
            .AsNoTracking()
            .Where(r => r.SurveyId == surveyId)
            .Select(r => new { r.QuestionId, r.Score, r.Comment })
            .ToListAsync(cancellationToken);

        var comments = responses.Where(r => r.Comment is not null).Select(r => r.Comment!).ToList();

        IReadOnlyList<SurveyQuestionResultDto> questionResults = [];

        int responseCount;
        double averageScore, nps;
        int promoters, passives, detractors;

        static int[] BuildDistribution(IEnumerable<int> scores)
        {
            var dist = new int[11];
            foreach (var s in scores) dist[Math.Clamp(s, 0, 10)]++;
            return dist;
        }

        IReadOnlyList<int> overallDistribution;

        if (questions.Count > 0)
        {
            // Multi-question: aggregate per question; top-level stats are averaged
            // across all question responses for an overall health number.
            var perQuestion = new List<SurveyQuestionResultDto>();
            foreach (var q in questions)
            {
                var qScores = responses.Where(r => r.QuestionId == q.Id).ToList();
                var qCount = qScores.Count;
                var qAvg = qCount == 0 ? 0 : qScores.Average(s => s.Score);
                var qPromoters = qScores.Count(s => s.Score >= 9);
                var qPassives = qScores.Count(s => s.Score is 7 or 8);
                var qDetractors = qScores.Count(s => s.Score <= 6);
                var qNps = qCount == 0 ? 0 : (qPromoters - qDetractors) / (double)qCount * 100;
                var qDist = BuildDistribution(qScores.Select(s => s.Score));
                perQuestion.Add(new SurveyQuestionResultDto(q.Id, q.Text, qCount, qAvg, qPromoters, qPassives, qDetractors, qNps, qDist));
            }

            questionResults = perQuestion;
            responseCount = questions.Count > 0 ? perQuestion.Max(q => q.ResponseCount) : 0;
            averageScore = perQuestion.Count > 0 ? perQuestion.Average(q => q.AverageScore) : 0;
            promoters = perQuestion.Count > 0 ? (int)perQuestion.Average(q => q.PromoterCount) : 0;
            passives = perQuestion.Count > 0 ? (int)perQuestion.Average(q => q.PassiveCount) : 0;
            detractors = perQuestion.Count > 0 ? (int)perQuestion.Average(q => q.DetractorCount) : 0;
            nps = perQuestion.Count > 0 ? perQuestion.Average(q => q.NpsScore) : 0;
            overallDistribution = BuildDistribution(responses.Select(r => r.Score));
        }
        else
        {
            // Legacy single-question
            responseCount = responses.Count;
            averageScore = responseCount == 0 ? 0 : responses.Average(s => s.Score);
            promoters = responses.Count(s => s.Score >= 9);
            passives = responses.Count(s => s.Score is 7 or 8);
            detractors = responses.Count(s => s.Score <= 6);
            nps = responseCount == 0 ? 0 : (promoters - detractors) / (double)responseCount * 100;
            overallDistribution = BuildDistribution(responses.Select(r => r.Score));
        }

        return new SurveyResultsDto(survey.Id, survey.Title, responseCount, averageScore, promoters, passives, detractors, nps, comments, questionResults, overallDistribution);
    }

    public async Task<IReadOnlyList<SurveyDto>> GetActiveForEmployee(Guid employeeId, CancellationToken cancellationToken)
    {
        var respondedSurveyIds = await _db.SurveyParticipants
            .AsNoTracking()
            .Where(p => p.EmployeeId == employeeId)
            .Select(p => p.SurveyId)
            .ToListAsync(cancellationToken);

        var employee = await _db.Employees.AsNoTracking()
            .Where(e => e.Id == employeeId)
            .Select(e => new { e.DepartmentId, e.BranchId })
            .SingleOrDefaultAsync(cancellationToken);
        if (employee is null) return [];

        // A survey targets whoever matches every dimension it sets — null on a
        // survey's side means "no restriction on this dimension", so one
        // scoped to a department only (no branch) still reaches every branch
        // within it, and vice versa. An employee with no department/branch of
        // their own only sees surveys with no targeting at all.
        var query = _db.Surveys.AsNoTracking()
            .Where(s => s.Status == SurveyStatus.Published && !respondedSurveyIds.Contains(s.Id))
            .Where(s =>
                (s.DepartmentId == null || s.DepartmentId == employee.DepartmentId) &&
                (s.BranchId == null || s.BranchId == employee.BranchId));

        return await Project(query.OrderByDescending(s => s.PublishedAt), cancellationToken);
    }

    private async Task<IReadOnlyList<SurveyDto>> Project(IQueryable<Survey> source, CancellationToken cancellationToken)
    {
        var surveys = await (
            from s in source
            join d in _db.Departments.AsNoTracking() on s.DepartmentId equals d.Id into departments
            from d in departments.DefaultIfEmpty()
            join b in _db.Branches.AsNoTracking() on s.BranchId equals b.Id into branches
            from b in branches.DefaultIfEmpty()
            select new
            {
                s.Id, s.Title, s.Description, Status = s.Status.ToString(), s.CreatedAt, s.PublishedAt, s.ClosedAt,
                s.Question, s.DepartmentId, DepartmentName = d != null ? d.Name : null,
                s.BranchId, BranchName = b != null ? b.Name : null, s.ScheduledCloseDate
            }
        ).ToListAsync(cancellationToken);

        if (surveys.Count == 0)
            return [];

        var surveyIds = surveys.Select(s => s.Id).ToList();
        var allQuestions = await _db.SurveyQuestions
            .AsNoTracking()
            .Where(q => surveyIds.Contains(q.SurveyId))
            .OrderBy(q => q.Order)
            .ToListAsync(cancellationToken);

        var questionsBySurvey = allQuestions
            .GroupBy(q => q.SurveyId)
            .ToDictionary(g => g.Key, g => g.Select(q => new SurveyQuestionDto(q.Id, q.Text, q.Order)).ToList());

        return surveys.Select(s => new SurveyDto(
            s.Id, s.Title, s.Description, s.Status, s.CreatedAt, s.PublishedAt, s.ClosedAt, s.Question,
            s.DepartmentId, s.DepartmentName, s.BranchId, s.BranchName, s.ScheduledCloseDate,
            questionsBySurvey.TryGetValue(s.Id, out var qs) ? qs : [])).ToList();
    }
}
