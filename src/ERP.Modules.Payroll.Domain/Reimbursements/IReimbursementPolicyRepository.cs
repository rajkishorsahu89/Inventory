namespace ERP.Modules.Payroll.Domain.Reimbursements;

public interface IReimbursementPolicyRepository
{
    Task<ReimbursementPolicy?> GetByCategory(Guid tenantId, ReimbursementCategory category, CancellationToken cancellationToken);
    Task Add(ReimbursementPolicy policy, CancellationToken cancellationToken);
}
