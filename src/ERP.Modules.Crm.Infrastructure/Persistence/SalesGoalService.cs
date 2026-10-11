using ERP.Modules.Crm.Application.SalesGoals;
using ERP.Modules.Crm.Domain.SalesGoals;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class SalesGoalService : ISalesGoalService
{
    private readonly CrmDbContext _db;

    public SalesGoalService(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<SalesGoalDto>> GetAll(CancellationToken ct)
        => await _db.SalesGoals
            .AsNoTracking()
            .OrderBy(g => g.PeriodKey)
            .Select(g => new SalesGoalDto(g.Id, g.UserId, g.Period.ToString(), g.PeriodKey, g.TargetAmount, g.CreatedAt, g.UpdatedAt))
            .ToListAsync(ct);

    public async Task<SalesGoalDto?> GetById(Guid id, CancellationToken ct)
        => await _db.SalesGoals
            .AsNoTracking()
            .Where(g => g.Id == id)
            .Select(g => new SalesGoalDto(g.Id, g.UserId, g.Period.ToString(), g.PeriodKey, g.TargetAmount, g.CreatedAt, g.UpdatedAt))
            .SingleOrDefaultAsync(ct);

    public async Task<Guid> Create(Guid tenantId, Guid? userId, GoalPeriod period, string periodKey, decimal targetAmount, CancellationToken ct)
    {
        var goal = SalesGoal.Create(tenantId, userId, period, periodKey, targetAmount);
        _db.SalesGoals.Add(goal);
        await _db.SaveChangesAsync(ct);
        return goal.Id;
    }

    public async Task Update(Guid id, decimal targetAmount, CancellationToken ct)
    {
        var goal = await _db.SalesGoals.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Goal not found.");
        goal.Update(targetAmount);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        var goal = await _db.SalesGoals.FindAsync([id], ct);
        if (goal is null) return;
        _db.SalesGoals.Remove(goal);
        await _db.SaveChangesAsync(ct);
    }
}
