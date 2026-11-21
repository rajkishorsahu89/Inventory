namespace ERP.Modules.HR.Domain.Leave;

public interface ILeaveCarryForwardRecordRepository
{
    Task<bool> ExistsForYearAsync(Guid tenantId, int year, CancellationToken ct);
    Task<IReadOnlyList<LeaveCarryForwardRecord>> GetForEmployeeAsync(Guid employeeId, int year, CancellationToken ct);
    Task<IReadOnlyList<(Guid EmployeeId, string LeaveType)>> GetAllEmployeeLeaveTypesAsync(Guid tenantId, CancellationToken ct);
    void Add(LeaveCarryForwardRecord record);
}
