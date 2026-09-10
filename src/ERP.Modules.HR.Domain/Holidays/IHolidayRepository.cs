namespace ERP.Modules.HR.Domain.Holidays;

public interface IHolidayRepository
{
    Task<IReadOnlySet<DateOnly>> GetDatesBetween(DateOnly start, DateOnly end, CancellationToken cancellationToken);
    Task<Holiday?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Holiday holiday, CancellationToken cancellationToken);
    Task Remove(Holiday holiday, CancellationToken cancellationToken);
}
