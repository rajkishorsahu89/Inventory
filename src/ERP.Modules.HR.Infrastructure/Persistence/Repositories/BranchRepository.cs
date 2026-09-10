using ERP.Modules.HR.Domain.Branches;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class BranchRepository : IBranchRepository
{
    private readonly HrDbContext _db;

    public BranchRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Branch?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Branches.SingleOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<bool> ExistsByName(Guid tenantId, string name, Guid? excludeId, CancellationToken cancellationToken)
        => _db.Branches.AnyAsync(b => b.TenantId == tenantId && b.Name == name && b.Id != excludeId, cancellationToken);

    public Task Add(Branch branch, CancellationToken cancellationToken)
    {
        _db.Branches.Add(branch);
        return Task.CompletedTask;
    }

    public Task Remove(Branch branch, CancellationToken cancellationToken)
    {
        _db.Branches.Remove(branch);
        return Task.CompletedTask;
    }
}
