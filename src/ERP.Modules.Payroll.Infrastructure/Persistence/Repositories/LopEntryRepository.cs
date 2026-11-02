using ERP.Modules.Payroll.Domain.Lop;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;

public class LopEntryRepository : ILopEntryRepository
{
    private readonly PayrollDbContext _db;

    public LopEntryRepository(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<LopEntry?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.LopEntries.SingleOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task<IReadOnlyList<LopEntry>> GetByPeriod(int month, int year, CancellationToken cancellationToken)
        => await _db.LopEntries
            .Where(l => l.Month == month && l.Year == year)
            .ToListAsync(cancellationToken);

    public Task Add(LopEntry entry, CancellationToken cancellationToken)
    {
        _db.LopEntries.Add(entry);
        return Task.CompletedTask;
    }

    public Task Remove(LopEntry entry, CancellationToken cancellationToken)
    {
        _db.LopEntries.Remove(entry);
        return Task.CompletedTask;
    }
}
