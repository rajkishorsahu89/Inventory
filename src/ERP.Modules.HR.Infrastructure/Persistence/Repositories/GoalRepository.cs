using ERP.Modules.HR.Domain.Performance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class GoalRepository : IGoalRepository
{
    private readonly HrDbContext _db;

    public GoalRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(Goal goal, CancellationToken cancellationToken)
    {
        _db.Goals.Add(goal);
        return Task.CompletedTask;
    }

    public Task<Goal?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Goals.SingleOrDefaultAsync(g => g.Id == id, cancellationToken);
}
