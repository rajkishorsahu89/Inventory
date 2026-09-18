using ERP.Modules.HR.Domain.Offboarding;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class OffboardingTaskRepository : IOffboardingTaskRepository
{
    private readonly HrDbContext _db;

    public OffboardingTaskRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<OffboardingTask?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.OffboardingTasks.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task Add(OffboardingTask task, CancellationToken cancellationToken)
    {
        _db.OffboardingTasks.Add(task);
        return Task.CompletedTask;
    }

    public Task Remove(OffboardingTask task, CancellationToken cancellationToken)
    {
        _db.OffboardingTasks.Remove(task);
        return Task.CompletedTask;
    }
}
