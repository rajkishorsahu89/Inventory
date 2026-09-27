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
        => await (
            from s in source
            join d in _db.Departments.AsNoTracking() on s.DepartmentId equals d.Id into departments
            from d in departments.DefaultIfEmpty()
            join b in _db.Branches.AsNoTracking() on s.BranchId equals b.Id into branches
            from b in branches.DefaultIfEmpty()
            select new SurveyDto(
                s.Id, s.Title, s.Description, s.Status.ToString(), s.CreatedAt, s.PublishedAt, s.ClosedAt, s.Question,
                s.DepartmentId, d != null ? d.Name : null, s.BranchId, b != null ? b.Name : null, s.ScheduledCloseDate)
        ).ToListAsync(cancellationToken);
}
