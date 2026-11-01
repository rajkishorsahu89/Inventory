namespace ERP.Modules.HR.Domain.ShiftRota;

public interface IShiftRotaRepository
{
    Task<ShiftRotaEntry?> GetById(Guid id, CancellationToken cancellationToken);
    Task<ShiftRotaEntry?> GetByEmployeeAndDate(Guid employeeId, DateOnly date, CancellationToken cancellationToken);
    Task<IReadOnlyList<ShiftRotaEntry>> GetByDateRange(DateOnly from, DateOnly to, CancellationToken cancellationToken);
    Task<IReadOnlyList<ShiftRotaEntry>> GetByEmployeeAndDateRange(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken);
    Task Add(ShiftRotaEntry entry, CancellationToken cancellationToken);
    void Remove(ShiftRotaEntry entry);
}
