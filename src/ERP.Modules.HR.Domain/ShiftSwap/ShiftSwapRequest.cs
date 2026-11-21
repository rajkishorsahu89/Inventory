using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.ShiftSwap;

public class ShiftSwapRequest : Entity
{
    public Guid RequestingEmployeeId { get; private set; }
    public Guid TargetEmployeeId { get; private set; }
    public DateOnly RequestingDate { get; private set; }   // date the requester wants to give away
    public DateOnly TargetDate { get; private set; }       // date the target employee will give away
    public string? Note { get; private set; }
    public ShiftSwapStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? PeerApprovedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public Guid? ResolvedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }

    private ShiftSwapRequest() { }

    public static ShiftSwapRequest Create(
        Guid tenantId,
        Guid requestingEmployeeId,
        Guid targetEmployeeId,
        DateOnly requestingDate,
        DateOnly targetDate,
        string? note)
    {
        if (requestingEmployeeId == Guid.Empty)
            throw new DomainException("Requesting employee is required.");
        if (targetEmployeeId == Guid.Empty)
            throw new DomainException("Target employee is required.");
        if (requestingEmployeeId == targetEmployeeId)
            throw new DomainException("Cannot swap a shift with yourself.");

        return new ShiftSwapRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RequestingEmployeeId = requestingEmployeeId,
            TargetEmployeeId = targetEmployeeId,
            RequestingDate = requestingDate,
            TargetDate = targetDate,
            Note = note?.Trim(),
            Status = ShiftSwapStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void PeerApprove()
    {
        if (Status != ShiftSwapStatus.Pending)
            throw new DomainException("Only a pending request can be peer-approved.");
        Status = ShiftSwapStatus.PeerApproved;
        PeerApprovedAt = DateTime.UtcNow;
    }

    public void ManagerApprove(Guid resolvedByUserId)
    {
        if (Status != ShiftSwapStatus.PeerApproved)
            throw new DomainException("Only a peer-approved request can be manager-approved.");
        Status = ShiftSwapStatus.Approved;
        ResolvedAt = DateTime.UtcNow;
        ResolvedByUserId = resolvedByUserId;
    }

    public void Reject(Guid resolvedByUserId, string? reason)
    {
        if (Status is ShiftSwapStatus.Approved or ShiftSwapStatus.Cancelled)
            throw new DomainException("Cannot reject a request that is already resolved.");
        Status = ShiftSwapStatus.Rejected;
        ResolvedAt = DateTime.UtcNow;
        ResolvedByUserId = resolvedByUserId;
        RejectionReason = reason?.Trim();
    }

    public void Cancel()
    {
        if (Status is ShiftSwapStatus.Approved or ShiftSwapStatus.Rejected)
            throw new DomainException("Cannot cancel a request that is already resolved.");
        Status = ShiftSwapStatus.Cancelled;
        ResolvedAt = DateTime.UtcNow;
    }
}
