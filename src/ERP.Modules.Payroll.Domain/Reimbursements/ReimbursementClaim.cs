using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.Reimbursements;

public class ReimbursementClaim : Entity
{
    public Guid EmployeeId { get; private set; }
    public ReimbursementCategory Category { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly ClaimDate { get; private set; }
    public string Description { get; private set; } = null!;
    public string? InvoiceNumber { get; private set; }
    public DateOnly? BillDate { get; private set; }
    public ReimbursementStatus Status { get; private set; }
    public DateTime RequestedAt { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public Guid? PayrollRunId { get; private set; }

    private ReimbursementClaim()
    {
        // EF Core
    }

    public static ReimbursementClaim Submit(
        Guid tenantId, Guid employeeId, ReimbursementCategory category, decimal amount, DateOnly claimDate, string description,
        string? invoiceNumber = null, DateOnly? billDate = null)
    {
        if (amount <= 0)
            throw new DomainException("Claim amount must be greater than zero.");

        return new ReimbursementClaim
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Category = category,
            Amount = amount,
            ClaimDate = claimDate,
            Description = description,
            InvoiceNumber = invoiceNumber,
            BillDate = billDate,
            Status = ReimbursementStatus.Pending,
            RequestedAt = DateTime.UtcNow
        };
    }

    public void Approve(Guid approverId)
    {
        if (Status != ReimbursementStatus.Pending)
            throw new DomainException($"This claim has already been {Status.ToString().ToLowerInvariant()}.");

        Status = ReimbursementStatus.Approved;
        DecidedBy = approverId;
        DecidedAt = DateTime.UtcNow;
    }

    // Called by SubmitClaimCommandHandler when the claim's amount is within its
    // category's configured ReimbursementPolicy.AutoApproveLimit — DecidedBy stays
    // null (no human decided this, policy did), which is how the read side tells
    // an auto-approval apart from one a person clicked Approve on.
    public void AutoApprove()
    {
        if (Status != ReimbursementStatus.Pending)
            throw new DomainException($"This claim has already been {Status.ToString().ToLowerInvariant()}.");

        Status = ReimbursementStatus.Approved;
        DecidedAt = DateTime.UtcNow;
    }

    public void Reject(Guid approverId)
    {
        if (Status != ReimbursementStatus.Pending)
            throw new DomainException($"This claim has already been {Status.ToString().ToLowerInvariant()}.");

        Status = ReimbursementStatus.Rejected;
        DecidedBy = approverId;
        DecidedAt = DateTime.UtcNow;
    }

    // Called by RunPayrollCommandHandler when this claim's amount is folded into
    // an employee's payroll item as a non-taxable payout.
    public void MarkPaid(Guid payrollRunId)
    {
        if (Status != ReimbursementStatus.Approved)
            throw new DomainException("Only an approved claim can be marked paid.");

        Status = ReimbursementStatus.Paid;
        PayrollRunId = payrollRunId;
    }

    // Compensates a reversed or discarded payroll run — the claim goes back to
    // Approved-and-unpaid so it can be picked up by a future run.
    public void RevertToApproved()
    {
        if (Status != ReimbursementStatus.Paid)
            throw new DomainException("Only a paid claim can be reverted.");

        Status = ReimbursementStatus.Approved;
        PayrollRunId = null;
    }
}
