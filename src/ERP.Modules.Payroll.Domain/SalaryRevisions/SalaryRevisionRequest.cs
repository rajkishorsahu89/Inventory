using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.SalaryRevisions;

// A manager-initiated request to change a direct report's compensation — unlike
// SetSalaryStructure (a direct, unilateral admin action), this is a two-step
// maker-checker flow: a manager proposes new figures, and whoever holds
// SalaryStructure.Set approves or rejects it. Approval is what actually creates
// the new effective-dated SalaryStructure row (see ApproveSalaryRevisionCommand) —
// this entity only ever records the request and its outcome, never salary state
// itself. Current* fields are a snapshot taken at request time (not a live
// reference to the SalaryStructure that was current then) so the audit trail
// still reads correctly even after later revisions change what's "current".
public class SalaryRevisionRequest : Entity
{
    public Guid EmployeeId { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public decimal CurrentBasic { get; private set; }
    public decimal CurrentHra { get; private set; }
    public decimal CurrentSpecialAllowance { get; private set; }
    public decimal ProposedBasic { get; private set; }
    public decimal ProposedHra { get; private set; }
    public decimal ProposedSpecialAllowance { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public string Reason { get; private set; } = null!;
    public SalaryRevisionStatus Status { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    public decimal CurrentGross => CurrentBasic + CurrentHra + CurrentSpecialAllowance;
    public decimal ProposedGross => ProposedBasic + ProposedHra + ProposedSpecialAllowance;

    private SalaryRevisionRequest()
    {
        // EF Core
    }

    public static SalaryRevisionRequest Request(
        Guid tenantId,
        Guid employeeId,
        Guid requestedByUserId,
        decimal currentBasic,
        decimal currentHra,
        decimal currentSpecialAllowance,
        decimal proposedBasic,
        decimal proposedHra,
        decimal proposedSpecialAllowance,
        DateOnly effectiveFrom,
        string reason)
    {
        if (proposedBasic <= 0)
            throw new DomainException("Proposed basic salary must be greater than zero.");
        if (proposedHra < 0 || proposedSpecialAllowance < 0)
            throw new DomainException("Salary components cannot be negative.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("A reason is required for a salary revision request.");

        return new SalaryRevisionRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            RequestedByUserId = requestedByUserId,
            CurrentBasic = currentBasic,
            CurrentHra = currentHra,
            CurrentSpecialAllowance = currentSpecialAllowance,
            ProposedBasic = proposedBasic,
            ProposedHra = proposedHra,
            ProposedSpecialAllowance = proposedSpecialAllowance,
            EffectiveFrom = effectiveFrom,
            Reason = reason.Trim(),
            Status = SalaryRevisionStatus.Pending,
            RequestedAt = DateTimeOffset.UtcNow
        };
    }

    public void Approve(Guid decidedByUserId) => Decide(SalaryRevisionStatus.Approved, decidedByUserId, null);

    public void Reject(Guid decidedByUserId, string rejectionReason)
    {
        if (string.IsNullOrWhiteSpace(rejectionReason))
            throw new DomainException("A rejection reason is required.");

        Decide(SalaryRevisionStatus.Rejected, decidedByUserId, rejectionReason.Trim());
    }

    private void Decide(SalaryRevisionStatus decision, Guid decidedByUserId, string? rejectionReason)
    {
        if (Status != SalaryRevisionStatus.Pending)
            throw new DomainException($"This salary revision request has already been {Status.ToString().ToLowerInvariant()}.");

        Status = decision;
        DecidedBy = decidedByUserId;
        DecidedAt = DateTimeOffset.UtcNow;
        RejectionReason = rejectionReason;
    }
}
