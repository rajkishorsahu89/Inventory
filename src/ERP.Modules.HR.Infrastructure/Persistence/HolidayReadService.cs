using ERP.Modules.HR.Application.Holidays;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class HolidayReadService : IHolidayReadService
{
    private readonly HrDbContext _db;

    public HolidayReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlySet<DateOnly>> GetDatesBetween(DateOnly start, DateOnly end, CancellationToken cancellationToken)
    {
        var dates = await _db.Holidays
            .AsNoTracking()
            .Where(h => h.Date >= start && h.Date <= end)
            .Select(h => h.Date)
            .ToListAsync(cancellationToken);

        return dates.ToHashSet();
    }

    public async Task<IReadOnlyList<HolidayDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Holidays
            .AsNoTracking()
            .OrderBy(h => h.Date)
            .Select(h => new HolidayDto(h.Id, h.Date, h.Name))
            .ToListAsync(cancellationToken);
}
