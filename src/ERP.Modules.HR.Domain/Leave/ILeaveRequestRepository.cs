namespace ERP.Modules.HR.Domain.Leave;

public interface ILeaveRequestRepository
{
    Task<LeaveRequest?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(LeaveRequest leaveRequest, CancellationToken cancellationToken);
}
