namespace ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;

public interface ILeaveRequestReadService
{
    Task<IReadOnlyList<LeaveRequestDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
