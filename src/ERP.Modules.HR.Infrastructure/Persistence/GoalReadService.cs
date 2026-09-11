using ERP.Modules.HR.Application.Performance.Goals;
using ERP.Modules.HR.Domain.Performance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class GoalReadService : IGoalReadService
{
    private readonly HrDbContext _db;

    public GoalReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<GoalDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.Goals.Where(g => g.EmployeeId == employeeId).OrderByDescending(g => g.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GoalDto>> GetForEmployees(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken)
        => await Project(_db.Goals.Where(g => employeeIds.Contains(g.EmployeeId)).OrderByDescending(g => g.CreatedAt))
            .ToListAsync(cancellationToken);

    private IQueryable<GoalDto> Project(IQueryable<Goal> source)
        => source
            .AsNoTracking()
            .Join(_db.Employees.AsNoTracking(), g => g.EmployeeId, e => e.Id, (g, e) => new GoalDto(
                g.Id,
                g.EmployeeId,
                e.FirstName + " " + e.LastName,
                g.Title,
                g.Description,
                g.DueDate,
                g.Status.ToString(),
                g.ProgressPercent,
                g.CreatedAt,
                g.UpdatedAt));
}
