using ERP.Modules.Payroll.Domain.Reimbursements;

namespace ERP.Modules.Payroll.Application.Reimbursements;

// Shared by ReversePayrollRunCommandHandler and DiscardPayrollRunCommandHandler —
// mirrors LoanRepaymentReversal's shape. Simpler than the loan case: a claim has
// no balance to restore, just a status to revert, so there's no equivalent of the
// loan's reopen-collision guard needed here.
internal static class ClaimPaymentReversal
{
    public static async Task Apply(Guid payrollRunId, IReimbursementClaimRepository claimRepository, CancellationToken cancellationToken)
    {
        var claims = await claimRepository.GetByPayrollRunId(payrollRunId, cancellationToken);
        foreach (var claim in claims)
            claim.RevertToApproved();
    }
}
