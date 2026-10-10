using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class AssignmentRuleRepository : IAssignmentRuleRepository
{
    private readonly CrmDbContext _db;
    public AssignmentRuleRepository(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<AssignmentRule>> GetAllAsync(CancellationToken ct)
        => await _db.AssignmentRules.OrderBy(r => r.Priority).ToListAsync(ct);

    public Task<AssignmentRule?> GetByIdAsync(Guid id, CancellationToken ct)
        => _db.AssignmentRules.FirstOrDefaultAsync(r => r.Id == id, ct);

    public void Add(AssignmentRule rule) => _db.AssignmentRules.Add(rule);
    public void Remove(AssignmentRule rule) => _db.AssignmentRules.Remove(rule);
}
