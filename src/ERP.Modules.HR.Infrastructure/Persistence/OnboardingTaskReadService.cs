using ERP.Modules.HR.Application.Onboarding;
using ERP.Modules.HR.Domain.Onboarding;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class OnboardingTaskReadService : IOnboardingTaskReadService
{
    private readonly HrDbContext _db;

    public OnboardingTaskReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<OnboardingTaskDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.OnboardingTasks
            .AsNoTracking()
            .Where(t => t.EmployeeId == employeeId)
            .OrderBy(t => t.Status)
            .ThenBy(t => t.CreatedAt)
            .Select(t => new OnboardingTaskDto(
                t.Id, t.EmployeeId, t.Title, t.Category.ToString(), t.Status.ToString(), t.DueDate, t.CompletedAt, t.CreatedAt))
            .ToListAsync(cancellationToken);
}
