namespace ERP.Modules.HR.Domain.Branches;

public interface IBranchRepository
{
    Task<Branch?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByName(Guid tenantId, string name, CancellationToken cancellationToken);
    Task Add(Branch branch, CancellationToken cancellationToken);
}
