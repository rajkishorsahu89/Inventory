namespace ERP.Modules.Payroll.Domain.Reimbursements;

public interface IReimbursementClaimRepository
{
    Task<ReimbursementClaim?> GetById(Guid id, CancellationToken cancellationToken);

    // Batched for the payroll run loop — one query for every employee being
    // processed, not one query per employee (see RunPayrollCommandHandler).
    Task<IReadOnlyList<ReimbursementClaim>> GetApprovedUnpaidByEmployeeIds(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken);

    // Used to compensate a reversed or discarded run.
    Task<IReadOnlyList<ReimbursementClaim>> GetByPayrollRunId(Guid payrollRunId, CancellationToken cancellationToken);

    Task Add(ReimbursementClaim claim, CancellationToken cancellationToken);
}
