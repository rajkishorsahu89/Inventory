namespace ERP.Modules.HR.Domain.Shifts;

public interface IShiftRepository
{
    Task<Shift?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByName(Guid tenantId, string name, Guid? excludeId, CancellationToken cancellationToken);
    Task Add(Shift shift, CancellationToken cancellationToken);
    Task Remove(Shift shift, CancellationToken cancellationToken);
}
