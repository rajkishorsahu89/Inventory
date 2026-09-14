namespace ERP.Modules.Payroll.Domain.Loans;

public interface ILoanRepository
{
    Task<Loan?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> HasActiveLoan(Guid employeeId, CancellationToken cancellationToken);

    // Batched for the payroll run loop — one query for every employee being
    // processed, not one query per employee (see RunPayrollCommandHandler).
    Task<IReadOnlyList<Loan>> GetActiveByEmployeeIds(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken);

    Task Add(Loan loan, CancellationToken cancellationToken);
}
