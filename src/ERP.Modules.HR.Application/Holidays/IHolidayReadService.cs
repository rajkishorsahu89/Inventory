namespace ERP.Modules.HR.Application.Holidays;

public interface IHolidayReadService
{
    Task<IReadOnlySet<DateOnly>> GetDatesBetween(DateOnly start, DateOnly end, CancellationToken cancellationToken);
    Task<IReadOnlyList<HolidayDto>> GetAll(CancellationToken cancellationToken);
}
