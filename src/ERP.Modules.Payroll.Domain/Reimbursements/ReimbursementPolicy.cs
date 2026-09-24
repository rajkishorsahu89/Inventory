using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.Reimbursements;

// One row per (tenant, category) — a claim in that category at or below
// AutoApproveLimit auto-approves on submission (see SubmitClaimCommandHandler);
// above it, or with no row at all for that category, a claim goes to the
// existing manual Pending → Approve/Reject flow unchanged. AutoApproveLimit of
// zero means "never auto-approve," the same as no row existing — a tenant can
// set every category to 0 rather than needing a separate delete action.
//
// ReceiptRequiredAbove works the same way but gates the approval step instead:
// a claim whose amount exceeds it cannot be approved (manually or automatically)
// until at least one receipt is attached — see ApproveClaimCommandHandler and
// SubmitClaimCommandHandler. Zero means "never require a receipt."
public class ReimbursementPolicy : Entity
{
    public ReimbursementCategory Category { get; private set; }
    public decimal AutoApproveLimit { get; private set; }
    public decimal ReceiptRequiredAbove { get; private set; }

    private ReimbursementPolicy()
    {
        // EF Core
    }

    public static ReimbursementPolicy Create(
        Guid tenantId, ReimbursementCategory category, decimal autoApproveLimit, decimal receiptRequiredAbove)
    {
        Validate(autoApproveLimit, receiptRequiredAbove);

        return new ReimbursementPolicy
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Category = category,
            AutoApproveLimit = autoApproveLimit,
            ReceiptRequiredAbove = receiptRequiredAbove
        };
    }

    public void Update(decimal autoApproveLimit, decimal receiptRequiredAbove)
    {
        Validate(autoApproveLimit, receiptRequiredAbove);
        AutoApproveLimit = autoApproveLimit;
        ReceiptRequiredAbove = receiptRequiredAbove;
    }

    public bool RequiresReceiptFor(decimal amount)
        => ReceiptRequiredAbove > 0 && amount > ReceiptRequiredAbove;

    private static void Validate(decimal autoApproveLimit, decimal receiptRequiredAbove)
    {
        if (autoApproveLimit < 0)
            throw new DomainException("Auto-approve limit cannot be negative.");
        if (receiptRequiredAbove < 0)
            throw new DomainException("Receipt-required threshold cannot be negative.");
    }
}
