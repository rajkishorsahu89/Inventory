namespace ERP.Modules.HR.Domain.Leave;

public interface ILeavePolicyRepository
{
    Task<LeavePolicy?> GetById(Guid id, CancellationToken cancellationToken);
    Task<LeavePolicy?> GetByCode(string code, CancellationToken cancellationToken);
    Task<IReadOnlyList<LeavePolicy>> GetAll(CancellationToken cancellationToken);
    Task Add(LeavePolicy policy, CancellationToken cancellationToken);
}
