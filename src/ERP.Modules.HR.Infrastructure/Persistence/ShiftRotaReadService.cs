using ERP.Modules.HR.Application.ShiftRota;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class ShiftRotaReadService : IShiftRotaReadService
{
    private readonly HrDbContext _context;

    public ShiftRotaReadService(HrDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ShiftRotaEntryDto>> GetByDateRange(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var entries = await _context.ShiftRotaEntries
            .Where(e => e.Date >= from && e.Date <= to)
            .Join(_context.Employees,
                e => e.EmployeeId,
                emp => emp.Id,
                (e, emp) => new { Entry = e, EmployeeName = emp.FirstName + " " + emp.LastName })
            .Join(_context.Shifts,
                x => x.Entry.ShiftId,
                s => s.Id,
                (x, s) => new ShiftRotaEntryDto(
                    x.Entry.Id,
                    x.Entry.EmployeeId,
                    x.EmployeeName,
                    s.Id,
                    s.Name,
                    s.StartTime.ToString("HH:mm"),
                    s.EndTime.ToString("HH:mm"),
                    x.Entry.Date))
            .ToListAsync(cancellationToken);

        return entries;
    }
}
