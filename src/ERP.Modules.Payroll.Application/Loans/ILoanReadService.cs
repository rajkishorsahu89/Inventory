namespace ERP.Modules.Payroll.Application.Loans;

public interface ILoanReadService
{
    Task<IReadOnlyList<LoanDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
    Task<IReadOnlyList<LoanDto>> GetPending(CancellationToken cancellationToken);
    Task<IReadOnlyList<LoanDto>> GetAll(CancellationToken cancellationToken);
}
