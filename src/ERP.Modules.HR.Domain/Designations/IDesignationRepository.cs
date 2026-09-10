namespace ERP.Modules.HR.Domain.Designations;

public interface IDesignationRepository
{
    Task<Designation?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByName(Guid tenantId, string name, Guid? excludeId, CancellationToken cancellationToken);
    Task Add(Designation designation, CancellationToken cancellationToken);
    Task Remove(Designation designation, CancellationToken cancellationToken);
}
