using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.Reimbursements;

// One row per (tenant, category) — a claim in that category at or below
// AutoApproveLimit auto-approves on submission (see SubmitClaimCommandHandler);
// above it, or with no row at all for that category, a claim goes to the
// existing manual Pending → Approve/Reject flow unchanged. AutoApproveLimit of
// zero means "never auto-approve," the same as no row existing — a tenant can
// set every category to 0 rather than needing a separate delete action.
public class ReimbursementPolicy : Entity
{
    public ReimbursementCategory Category { get; private set; }
    public decimal AutoApproveLimit { get; private set; }

    private ReimbursementPolicy()
    {
        // EF Core
    }

    public static ReimbursementPolicy Create(Guid tenantId, ReimbursementCategory category, decimal autoApproveLimit)
    {
        Validate(autoApproveLimit);

        return new ReimbursementPolicy
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Category = category,
            AutoApproveLimit = autoApproveLimit
        };
    }

    public void UpdateLimit(decimal autoApproveLimit)
    {
        Validate(autoApproveLimit);
        AutoApproveLimit = autoApproveLimit;
    }

    private static void Validate(decimal autoApproveLimit)
    {
        if (autoApproveLimit < 0)
            throw new DomainException("Auto-approve limit cannot be negative.");
    }
}
