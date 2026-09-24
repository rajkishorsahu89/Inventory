using ERP.Modules.Payroll.Application.Reimbursements;
using ERP.Modules.Payroll.Domain.Reimbursements;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class ReimbursementPolicyReadService : IReimbursementPolicyReadService
{
    private readonly PayrollDbContext _db;

    public ReimbursementPolicyReadService(PayrollDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ReimbursementPolicyDto>> GetAll(Guid tenantId, CancellationToken cancellationToken)
    {
        var stored = await _db.ReimbursementPolicies
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .ToDictionaryAsync(p => p.Category, p => (p.AutoApproveLimit, p.ReceiptRequiredAbove), cancellationToken);

        return Enum.GetValues<ReimbursementCategory>()
            .Select(c =>
            {
                var (autoApproveLimit, receiptRequiredAbove) = stored.GetValueOrDefault(c, (0m, 0m));
                return new ReimbursementPolicyDto(c.ToString(), autoApproveLimit, receiptRequiredAbove);
            })
            .ToList();
    }
}
