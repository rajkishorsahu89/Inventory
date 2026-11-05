using ERP.Modules.HR.Application.Recruitment.CandidatePortal;
using ERP.Modules.HR.Application.Recruitment.Interviews;
using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class InterviewReadService : IInterviewReadService
{
    private readonly HrDbContext _db;

    public InterviewReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<InterviewDto>> GetForApplication(Guid jobApplicationId, CancellationToken cancellationToken)
        => await Project(_db.Interviews.AsNoTracking().Where(i => i.JobApplicationId == jobApplicationId).OrderBy(i => i.ScheduledAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CandidateInterviewDto>> GetForApplicationCandidateView(Guid applicationId, Guid candidateId, CancellationToken cancellationToken)
    {
        var owned = await _db.JobApplications.IgnoreQueryFilters()
            .AnyAsync(a => a.Id == applicationId && a.CandidateId == candidateId, cancellationToken);
        if (!owned) return Array.Empty<CandidateInterviewDto>();

        return await (from i in _db.Interviews.IgnoreQueryFilters().Where(i => i.JobApplicationId == applicationId).OrderBy(i => i.ScheduledAt)
                      join e in _db.Employees.IgnoreQueryFilters() on i.InterviewerEmployeeId equals e.Id
                      select new CandidateInterviewDto(i.Id, i.RoundLabel, e.FirstName + " " + e.LastName, i.ScheduledAt, i.Notes, i.CandidateStatus))
                     .ToListAsync(cancellationToken);
    }

    private IQueryable<InterviewDto> Project(IQueryable<Interview> source)
        => from i in source
           join e in _db.Employees.AsNoTracking() on i.InterviewerEmployeeId equals e.Id
           select new InterviewDto(
               i.Id,
               i.JobApplicationId,
               i.InterviewerEmployeeId,
               e.FirstName + " " + e.LastName,
               i.ScheduledAt,
               i.RoundLabel,
               i.Notes,
               i.Rating,
               i.TechnicalRating,
               i.CommunicationRating,
               i.ProblemSolvingRating,
               i.CultureFitRating,
               i.Feedback,
               i.FeedbackSubmittedAt);
}
