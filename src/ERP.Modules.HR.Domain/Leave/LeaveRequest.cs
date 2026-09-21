using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Leave;

public class LeaveRequest : Entity
{
    public Guid EmployeeId { get; private set; }
    public string LeaveType { get; private set; } = null!;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public string Reason { get; private set; } = null!;
    public LeaveStatus Status { get; private set; }
    public DateTime RequestedAt { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }

    private LeaveRequest()
    {
        // EF Core
    }

    public static LeaveRequest Request(
        Guid tenantId,
        Guid employeeId,
        string leaveType,
        DateOnly startDate,
        DateOnly endDate,
        string reason)
    {
        if (string.IsNullOrWhiteSpace(leaveType))
            throw new DomainException("Leave type is required.");
        if (endDate < startDate)
            throw new DomainException("Leave end date cannot be before the start date.");

        return new LeaveRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            LeaveType = leaveType,
            StartDate = startDate,
            EndDate = endDate,
            Reason = reason,
            Status = LeaveStatus.Pending,
            RequestedAt = DateTime.UtcNow
        };
    }

    public void Approve(Guid approverId) => Decide(LeaveStatus.Approved, approverId);

    public void Reject(Guid approverId) => Decide(LeaveStatus.Rejected, approverId);

    public void Cancel()
    {
        if (Status != LeaveStatus.Pending)
            throw new DomainException("Only a pending leave request can be cancelled.");

        Status = LeaveStatus.Cancelled;
    }

    private void Decide(LeaveStatus decision, Guid approverId)
    {
        if (Status != LeaveStatus.Pending)
            throw new DomainException($"This leave request has already been {Status.ToString().ToLowerInvariant()}.");

        Status = decision;
        DecidedBy = approverId;
        DecidedAt = DateTime.UtcNow;
    }
}
