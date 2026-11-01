using ERP.Modules.HR.Domain.ShiftRota;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class ShiftRotaRepository : IShiftRotaRepository
{
    private readonly HrDbContext _context;

    public ShiftRotaRepository(HrDbContext context)
    {
        _context = context;
    }

    public Task<ShiftRotaEntry?> GetById(Guid id, CancellationToken cancellationToken)
        => _context.ShiftRotaEntries.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<ShiftRotaEntry?> GetByEmployeeAndDate(Guid employeeId, DateOnly date, CancellationToken cancellationToken)
        => _context.ShiftRotaEntries.FirstOrDefaultAsync(e => e.EmployeeId == employeeId && e.Date == date, cancellationToken);

    public async Task<IReadOnlyList<ShiftRotaEntry>> GetByDateRange(DateOnly from, DateOnly to, CancellationToken cancellationToken)
        => await _context.ShiftRotaEntries.Where(e => e.Date >= from && e.Date <= to).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ShiftRotaEntry>> GetByEmployeeAndDateRange(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
        => await _context.ShiftRotaEntries.Where(e => e.EmployeeId == employeeId && e.Date >= from && e.Date <= to).ToListAsync(cancellationToken);

    public async Task Add(ShiftRotaEntry entry, CancellationToken cancellationToken)
        => await _context.ShiftRotaEntries.AddAsync(entry, cancellationToken);

    public void Remove(ShiftRotaEntry entry)
        => _context.ShiftRotaEntries.Remove(entry);
}
