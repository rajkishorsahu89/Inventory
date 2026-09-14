using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Loans;
using ERP.Modules.Payroll.Domain.PayrollRuns;

namespace ERP.Modules.Payroll.Application.Loans;

// Shared by ReversePayrollRunCommandHandler and DiscardPayrollRunCommandHandler —
// both need to undo whatever loan repayments were recorded when the run's items
// were created. Kept in one place because the reopen-collision guard below is
// easy to get right once and easy to silently miss if duplicated in two handlers.
internal static class LoanRepaymentReversal
{
    public static async Task Apply(IReadOnlyCollection<PayrollItem> items, ILoanRepository loanRepository, CancellationToken cancellationToken)
    {
        foreach (var item in items.Where(i => i.LoanId is not null && i.LoanDeduction > 0))
        {
            var loan = await loanRepository.GetById(item.LoanId!.Value, cancellationToken);
            if (loan is null)
                continue;

            // Reopening this loan from Closed back to Active would collide with the
            // filtered unique index if the employee already took out a different
            // loan since — that would otherwise surface as an unmapped 500 instead
            // of a clean, actionable error.
            if (loan.Status == LoanStatus.Closed && await loanRepository.HasActiveLoan(loan.EmployeeId, cancellationToken))
                throw new DomainException(
                    $"Cannot reverse this run — employee {loan.EmployeeId} has taken out a new active loan since. Close it before reversing.");

            loan.ReverseRepayment(item.LoanDeduction);
        }
    }
}
