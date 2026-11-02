using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.Bonuses;

// Admin-initiated only — unlike Loan/ReimbursementClaim there is no employee
// request or approval step; the grant action itself, gated by Bonus.Manage,
// is the authorization.
public class Bonus : Entity
{
    public Guid EmployeeId { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = null!;
    public Guid GrantedBy { get; private set; }
    public DateTime GrantedAt { get; private set; }
    public BonusStatus Status { get; private set; }
    public Guid? PayrollRunId { get; private set; }

    private Bonus()
    {
        // EF Core
    }

    public static Bonus Grant(Guid tenantId, Guid employeeId, decimal amount, string reason, Guid grantedBy)
    {
        if (amount <= 0)
            throw new DomainException("Bonus amount must be greater than zero.");

        return new Bonus
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Amount = amount,
            Reason = reason,
            GrantedBy = grantedBy,
            GrantedAt = DateTime.UtcNow,
            Status = BonusStatus.Pending
        };
    }

    // Called by RunPayrollCommandHandler when this bonus is folded into an
    // employee's payroll item as taxable income.
    public void MarkPaid(Guid payrollRunId)
    {
        if (Status != BonusStatus.Pending)
            throw new DomainException("This bonus has already been paid.");

        Status = BonusStatus.Paid;
        PayrollRunId = payrollRunId;
    }

    // Compensates a reversed or discarded payroll run — the bonus goes back to
    // Pending so it can be picked up by a future run.
    public void RevertToPending()
    {
        if (Status != BonusStatus.Paid)
            throw new DomainException("Only a paid bonus can be reverted.");

        Status = BonusStatus.Pending;
        PayrollRunId = null;
    }

    public void Update(decimal amount, string reason)
    {
        if (Status != BonusStatus.Pending)
            throw new DomainException("Only a pending bonus can be edited.");

        if (amount <= 0)
            throw new DomainException("Bonus amount must be greater than zero.");

        Amount = amount;
        Reason = reason;
    }

    // Cancel removes the bonus from the DB (see CancelBonusCommandHandler).
    // Guard: only pending bonuses can be cancelled — paid ones are permanent payroll records.
    public void EnsureCanCancel()
    {
        if (Status != BonusStatus.Pending)
            throw new DomainException("Only a pending bonus can be cancelled.");
    }
}
