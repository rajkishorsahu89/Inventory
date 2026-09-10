namespace ERP.Modules.HR.Application.Branches;

public interface IBranchReadService
{
    Task<IReadOnlyList<BranchDto>> GetAll(CancellationToken cancellationToken);
}
