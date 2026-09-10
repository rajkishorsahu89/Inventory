namespace ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;

public interface ILeaveRequestReadService
{
    Task<IReadOnlyList<LeaveRequestDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeaveRequestDto>> GetPending(CancellationToken cancellationToken);

    Task<IReadOnlyList<LeaveRequestDto>> GetAll(CancellationToken cancellationToken);
}
