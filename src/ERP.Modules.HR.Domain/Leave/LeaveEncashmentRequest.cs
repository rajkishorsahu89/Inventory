using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Leave;

public class LeaveEncashmentRequest : Entity
{
    public Guid EmployeeId { get; private set; }
    public string LeaveType { get; private set; } = null!;
    public int Days { get; private set; }
    public EncashmentStatus Status { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }

    private LeaveEncashmentRequest() { }

    public static LeaveEncashmentRequest Create(Guid tenantId, Guid employeeId, string leaveType, int days)
    {
        if (string.IsNullOrWhiteSpace(leaveType))
            throw new DomainException("Leave type is required.");
        if (days <= 0)
            throw new DomainException("Days to encash must be greater than zero.");

        return new LeaveEncashmentRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            LeaveType = leaveType.Trim(),
            Days = days,
            Status = EncashmentStatus.Pending,
            RequestedAt = DateTimeOffset.UtcNow
        };
    }

    public void Process()
    {
        if (Status != EncashmentStatus.Pending)
            throw new DomainException("Only a pending encashment request can be processed.");
        Status = EncashmentStatus.Processed;
        ProcessedAt = DateTimeOffset.UtcNow;
    }

    public void Reject()
    {
        if (Status != EncashmentStatus.Pending)
            throw new DomainException("Only a pending encashment request can be rejected.");
        Status = EncashmentStatus.Rejected;
        ProcessedAt = DateTimeOffset.UtcNow;
    }
}
