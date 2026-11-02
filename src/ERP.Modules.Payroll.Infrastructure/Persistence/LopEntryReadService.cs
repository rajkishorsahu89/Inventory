using ERP.Modules.Payroll.Application.Lop;
using ERP.Modules.Payroll.Domain.Lop;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class LopEntryReadService : ILopEntryReadService
{
    private readonly PayrollDbContext _db;

    public LopEntryReadService(PayrollDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<LopEntryDto>> GetAll(int? month, int? year, CancellationToken cancellationToken)
    {
        var query = _db.LopEntries.AsNoTracking();

        if (month.HasValue)
            query = query.Where(l => l.Month == month.Value);
        if (year.HasValue)
            query = query.Where(l => l.Year == year.Value);

        return await query
            .OrderBy(l => l.Year).ThenBy(l => l.Month).ThenBy(l => l.EmployeeId)
            .Select(l => new LopEntryDto(l.Id, l.EmployeeId, l.Month, l.Year, l.LopDays, l.Reason, l.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
