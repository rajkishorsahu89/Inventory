namespace ERP.Modules.HR.Application.Leave;

public interface ILeavePolicyReadService
{
    Task<IReadOnlyList<LeavePolicyDto>> GetAll(CancellationToken cancellationToken);
}
