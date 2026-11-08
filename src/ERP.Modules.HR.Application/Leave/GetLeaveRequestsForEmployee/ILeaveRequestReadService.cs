namespace ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;

public interface ILeaveRequestReadService
{
    Task<LeaveRequestDto?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeaveRequestDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeaveRequestDto>> GetPending(CancellationToken cancellationToken);

    Task<IReadOnlyList<LeaveRequestDto>> GetAll(CancellationToken cancellationToken);

    // Manager-scoped pending queue — employeeIds is the caller's direct reports
    // (resolved from Employee.ManagerId), not a caller-supplied filter, so this can
    // never be used to see another manager's team's pending requests.
    Task<IReadOnlyList<LeaveRequestDto>> GetPendingForEmployees(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken);

    // All statuses for a set of employees — same scoping guarantee as above.
    Task<IReadOnlyList<LeaveRequestDto>> GetForEmployees(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken);
}
