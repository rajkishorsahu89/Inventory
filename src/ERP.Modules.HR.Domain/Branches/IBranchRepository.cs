namespace ERP.Modules.HR.Domain.Branches;

public interface IBranchRepository
{
    Task<Branch?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByName(Guid tenantId, string name, Guid? excludeId, CancellationToken cancellationToken);
    Task Add(Branch branch, CancellationToken cancellationToken);
    Task Remove(Branch branch, CancellationToken cancellationToken);
}
