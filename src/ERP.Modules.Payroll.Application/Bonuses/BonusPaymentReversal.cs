using ERP.Modules.Payroll.Domain.Bonuses;

namespace ERP.Modules.Payroll.Application.Bonuses;

// Shared by ReversePayrollRunCommandHandler and DiscardPayrollRunCommandHandler —
// mirrors ClaimPaymentReversal's shape.
internal static class BonusPaymentReversal
{
    public static async Task Apply(Guid payrollRunId, IBonusRepository bonusRepository, CancellationToken cancellationToken)
    {
        var bonuses = await bonusRepository.GetByPayrollRunId(payrollRunId, cancellationToken);
        foreach (var bonus in bonuses)
            bonus.RevertToPending();
    }
}
