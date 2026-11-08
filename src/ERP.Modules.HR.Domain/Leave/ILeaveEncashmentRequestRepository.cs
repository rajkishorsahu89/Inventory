namespace ERP.Modules.HR.Domain.Leave;

public interface ILeaveEncashmentRequestRepository
{
    Task Add(LeaveEncashmentRequest request, CancellationToken cancellationToken);
    Task<LeaveEncashmentRequest?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<LeaveEncashmentRequest>> GetAll(CancellationToken cancellationToken);
}
