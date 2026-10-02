using ERP.Modules.HR.Application.Performance.Reviews;
using ERP.Modules.HR.Domain.Performance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class PerformanceReviewReadService : IPerformanceReviewReadService
{
    private readonly HrDbContext _db;

    public PerformanceReviewReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<ReviewDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.PerformanceReviews.Where(r => r.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ReviewDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.PerformanceReviews.Where(r => r.EmployeeId == employeeId).OrderByDescending(r => r.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ReviewDto>> GetForEmployees(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken)
        => await Project(_db.PerformanceReviews.Where(r => employeeIds.Contains(r.EmployeeId)).OrderByDescending(r => r.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ReviewDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.PerformanceReviews.OrderByDescending(r => r.PeriodStart).ThenByDescending(r => r.CreatedAt))
            .ToListAsync(cancellationToken);

    private IQueryable<ReviewDto> Project(IQueryable<PerformanceReview> source)
        => source
            .AsNoTracking()
            .Join(_db.Employees.AsNoTracking(), r => r.EmployeeId, e => e.Id, (r, e) => new { Review = r, EmployeeName = e.FirstName + " " + e.LastName })
            .Join(_db.Employees.AsNoTracking(), x => x.Review.ReviewerId, e => e.Id, (x, e) => new ReviewDto(
                x.Review.Id,
                x.Review.EmployeeId,
                x.EmployeeName,
                x.Review.ReviewerId,
                e.FirstName + " " + e.LastName,
                x.Review.PeriodStart,
                x.Review.PeriodEnd,
                x.Review.Status.ToString(),
                x.Review.OverallRating,
                x.Review.ManagerComments,
                x.Review.EmployeeComments,
                x.Review.SelfRating,
                x.Review.SelfComments,
                x.Review.CreatedAt,
                x.Review.SubmittedAt,
                x.Review.AcknowledgedAt,
                x.Review.SelfAssessedAt));
}
