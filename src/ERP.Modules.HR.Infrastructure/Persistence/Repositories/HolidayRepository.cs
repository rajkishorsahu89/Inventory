using ERP.Modules.HR.Domain.Holidays;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class HolidayRepository : IHolidayRepository
{
    private readonly HrDbContext _db;

    public HolidayRepository(HrDbContext db)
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

    public Task<Holiday?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Holidays.SingleOrDefaultAsync(h => h.Id == id, cancellationToken);

    public Task Add(Holiday holiday, CancellationToken cancellationToken)
    {
        _db.Holidays.Add(holiday);
        return Task.CompletedTask;
    }

    public Task Remove(Holiday holiday, CancellationToken cancellationToken)
    {
        _db.Holidays.Remove(holiday);
        return Task.CompletedTask;
    }
}
