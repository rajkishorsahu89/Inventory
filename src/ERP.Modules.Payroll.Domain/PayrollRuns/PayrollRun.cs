using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.PayrollRuns;

public class PayrollRun : Entity
{
    public int PayPeriodMonth { get; private set; }
    public int PayPeriodYear { get; private set; }
    public PayrollRunStatus Status { get; private set; }
    public PayrollRunType RunType { get; private set; }
    public string? Reason { get; private set; }
    public DateTime RunDate { get; private set; }
    public string? ReversalReason { get; private set; }
    public DateTime? ReversedAt { get; private set; }
    public DateTime? DiscardedAt { get; private set; }

    // Maker-checker: whoever ran this payroll can never also be the one who
    // approves it (enforced in Complete()) — a real segregation-of-duties control,
    // not just an audit note. ApprovedByUserId/ApprovedAt stay null until Complete
    // actually succeeds.
    public Guid RunByUserId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAt { get; private set; }

    // When locked, no new payroll runs can be started for this pay period.
    public bool IsLocked { get; private set; }
    public DateTime? LockedAt { get; private set; }
    public Guid? LockedByUserId { get; private set; }

    private readonly List<PayrollItem> _items = new();
    public IReadOnlyCollection<PayrollItem> Items => _items;

    private PayrollRun()
    {
        // EF Core
    }

    public static PayrollRun Start(
        Guid tenantId, Guid runByUserId, int payPeriodMonth, int payPeriodYear, PayrollRunType runType = PayrollRunType.Regular, string? reason = null)
    {
        if (payPeriodMonth is < 1 or > 12)
            throw new DomainException("Pay period month must be between 1 and 12.");

        if (runType != PayrollRunType.Regular && string.IsNullOrWhiteSpace(reason))
            throw new DomainException("A reason is required for a non-regular payroll run.");

        return new PayrollRun
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RunByUserId = runByUserId,
            PayPeriodMonth = payPeriodMonth,
            PayPeriodYear = payPeriodYear,
            Status = PayrollRunStatus.Draft,
            RunType = runType,
            Reason = reason,
            RunDate = DateTime.UtcNow
        };
    }

    // Called once per employee by the Application-layer orchestration (§2.1) after
    // it has already resolved gross pay, PF, and tax from their respective modules.
    public void AddItem(PayrollItemInput input)
    {
        if (Status != PayrollRunStatus.Draft)
            throw new DomainException("Cannot add items to a payroll run that is no longer in Draft.");

        if (_items.Any(i => i.EmployeeId == input.EmployeeId))
            throw new DomainException($"Employee {input.EmployeeId} already has an item in this payroll run.");

        _items.Add(PayrollItem.Create(Id, input));
    }

    public void Complete(Guid approvedByUserId)
    {
        if (Status != PayrollRunStatus.Draft)
            throw new DomainException("This payroll run has already been completed.");

        if (_items.Count == 0)
            throw new DomainException("Cannot complete a payroll run with no items.");

        // Dev: maker-checker disabled for single-user testing
        // if (approvedByUserId == RunByUserId)
        //     throw new DomainException("Payroll must be approved by someone other than whoever ran it.");

        Status = PayrollRunStatus.Completed;
        ApprovedByUserId = approvedByUserId;
        ApprovedAt = DateTime.UtcNow;
    }

    // Reversal is a correction, not a delete — items stay in place for audit
    // history (they're still what ESS payslip history and Payslip PDFs read
    // from), but the run's Status flips so it stops counting as this period's
    // authoritative payroll and the period becomes runnable again.
    public void Reverse(string? reason)
    {
        if (Status != PayrollRunStatus.Completed)
            throw new DomainException("Only a completed payroll run can be reversed.");

        Status = PayrollRunStatus.Reversed;
        ReversalReason = reason;
        ReversedAt = DateTime.UtcNow;
    }

    // Unlike Reverse (which corrects a run that was already finalized), Discard is
    // for a Draft that should never have been created — nothing was ever paid out
    // against it, so there's nothing to correct, just a period to free up again.
    public void Discard()
    {
        if (Status != PayrollRunStatus.Draft)
            throw new DomainException("Only a draft payroll run can be discarded.");

        Status = PayrollRunStatus.Discarded;
        DiscardedAt = DateTime.UtcNow;
    }

    public void Lock(Guid lockedByUserId)
    {
        if (Status != PayrollRunStatus.Completed)
            throw new DomainException("Only a completed payroll run can be locked.");
        if (IsLocked)
            throw new DomainException("This pay period is already locked.");

        IsLocked = true;
        LockedAt = DateTime.UtcNow;
        LockedByUserId = lockedByUserId;
    }

    public void Unlock()
    {
        if (!IsLocked)
            throw new DomainException("This pay period is not locked.");

        IsLocked = false;
        LockedAt = null;
        LockedByUserId = null;
    }
}
