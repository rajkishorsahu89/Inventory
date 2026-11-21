using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Leave;

// Materialised carry-forward amounts locked in by the year-end worker.
// Once a record exists for (EmployeeId, Year, LeaveType) the balance query
// uses it directly instead of recomputing from prior-year requests, so
// mid-year policy changes cannot retroactively alter what was granted.
public class LeaveCarryForwardRecord : Entity
{
    public Guid EmployeeId { get; private set; }
    public int Year { get; private set; }
    public string LeaveType { get; private set; } = null!;
    public int CarriedForwardDays { get; private set; }
    public DateTime ProcessedAt { get; private set; }

    private LeaveCarryForwardRecord() { }

    public static LeaveCarryForwardRecord Create(
        Guid tenantId, Guid employeeId, int year, string leaveType, int carriedForwardDays)
    {
        if (string.IsNullOrWhiteSpace(leaveType))
            throw new DomainException("Leave type is required.");
        if (carriedForwardDays < 0)
            throw new DomainException("Carried-forward days cannot be negative.");

        return new LeaveCarryForwardRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Year = year,
            LeaveType = leaveType.Trim(),
            CarriedForwardDays = carriedForwardDays,
            ProcessedAt = DateTime.UtcNow
        };
    }
}
