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

    private IQueryable<InterviewDto> Project(IQueryable<Interview> source)
        => from i in source
           join e in _db.Employees.AsNoTracking() on i.InterviewerEmployeeId equals e.Id
           select new InterviewDto(
               i.Id,
               i.JobApplicationId,
               i.InterviewerEmployeeId,
               e.FirstName + " " + e.LastName,
               i.ScheduledAt,
               i.Notes,
               i.Rating,
               i.Feedback,
               i.FeedbackSubmittedAt);
}
