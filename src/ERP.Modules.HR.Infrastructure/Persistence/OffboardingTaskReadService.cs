using ERP.Modules.HR.Application.Offboarding;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class OffboardingTaskReadService : IOffboardingTaskReadService
{
    private readonly HrDbContext _db;

    public OffboardingTaskReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<OffboardingTaskDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.OffboardingTasks
            .AsNoTracking()
            .Where(t => t.EmployeeId == employeeId)
            .OrderBy(t => t.Status)
            .ThenBy(t => t.CreatedAt)
            .Select(t => new OffboardingTaskDto(
                t.Id, t.EmployeeId, t.Title, t.Category.ToString(), t.Status.ToString(), t.DueDate, t.CompletedAt, t.CreatedAt))
            .ToListAsync(cancellationToken);
}
