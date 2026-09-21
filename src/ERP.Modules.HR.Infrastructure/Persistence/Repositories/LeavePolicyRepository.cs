using ERP.Modules.HR.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class LeavePolicyRepository : ILeavePolicyRepository
{
    private readonly HrDbContext _db;

    public LeavePolicyRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<LeavePolicy?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.LeavePolicies.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<LeavePolicy?> GetByCode(string code, CancellationToken cancellationToken)
        => _db.LeavePolicies.SingleOrDefaultAsync(p => p.Code == code, cancellationToken);

    public async Task<IReadOnlyList<LeavePolicy>> GetAll(CancellationToken cancellationToken)
        => await _db.LeavePolicies.OrderBy(p => p.Name).ToListAsync(cancellationToken);

    public Task Add(LeavePolicy policy, CancellationToken cancellationToken)
    {
        _db.LeavePolicies.Add(policy);
        return Task.CompletedTask;
    }
}
