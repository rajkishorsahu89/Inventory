namespace ERP.Modules.HR.Domain.Leave;

public interface ILeaveRequestRepository
{
    Task<LeaveRequest?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(LeaveRequest leaveRequest, CancellationToken cancellationToken);

    // Pending or Approved only — a Rejected/Cancelled request shouldn't block a new
    // one over the same dates.
    Task<bool> HasOverlapping(Guid employeeId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeaveRequest>> GetApprovedForEmployeeInYear(Guid employeeId, LeaveType leaveType, int year, CancellationToken cancellationToken);
}
