using ERP.Modules.Payroll.Domain.Reimbursements;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;

public class ReimbursementPolicyRepository : IReimbursementPolicyRepository
{
    private readonly PayrollDbContext _db;

    public ReimbursementPolicyRepository(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<ReimbursementPolicy?> GetByCategory(Guid tenantId, ReimbursementCategory category, CancellationToken cancellationToken)
        => _db.ReimbursementPolicies.SingleOrDefaultAsync(p => p.TenantId == tenantId && p.Category == category, cancellationToken);

    public Task Add(ReimbursementPolicy policy, CancellationToken cancellationToken)
    {
        _db.ReimbursementPolicies.Add(policy);
        return Task.CompletedTask;
    }
}
