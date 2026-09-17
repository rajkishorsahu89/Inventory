namespace ERP.Modules.Payroll.Domain.Reimbursements;

public interface IReimbursementReceiptRepository
{
    Task Add(ReimbursementReceipt receipt, CancellationToken cancellationToken);

    Task<ReimbursementReceipt?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReimbursementReceipt>> GetByClaimId(Guid claimId, CancellationToken cancellationToken);

    Task Remove(ReimbursementReceipt receipt, CancellationToken cancellationToken);
}
