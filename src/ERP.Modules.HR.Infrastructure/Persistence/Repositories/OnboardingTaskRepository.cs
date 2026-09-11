using ERP.Modules.HR.Domain.Onboarding;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class OnboardingTaskRepository : IOnboardingTaskRepository
{
    private readonly HrDbContext _db;

    public OnboardingTaskRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<OnboardingTask?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.OnboardingTasks.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task Add(OnboardingTask task, CancellationToken cancellationToken)
    {
        _db.OnboardingTasks.Add(task);
        return Task.CompletedTask;
    }

    public Task Remove(OnboardingTask task, CancellationToken cancellationToken)
    {
        _db.OnboardingTasks.Remove(task);
        return Task.CompletedTask;
    }
}
