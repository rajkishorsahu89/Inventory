namespace ERP.Modules.Payroll.Application.Reimbursements;

public interface IReimbursementClaimReadService
{
    Task<IReadOnlyList<ReimbursementClaimDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ReimbursementClaimDto>> GetPending(CancellationToken cancellationToken);
    Task<IReadOnlyList<ReimbursementClaimDto>> GetAll(CancellationToken cancellationToken);
}
