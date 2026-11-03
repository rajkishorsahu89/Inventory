using ERP.Modules.Tax.Domain.TaxDeclarationWindows;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

public class TaxDeclarationWindowRepository : ITaxDeclarationWindowRepository
{
    private readonly TaxDbContext _db;

    public TaxDeclarationWindowRepository(TaxDbContext db)
    {
        _db = db;
    }

    public Task<TaxDeclarationWindow?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.TaxDeclarationWindows.SingleOrDefaultAsync(w => w.Id == id, cancellationToken);

    public Task<TaxDeclarationWindow?> GetActiveForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return _db.TaxDeclarationWindows
            .SingleOrDefaultAsync(w => w.FinancialYearStartYear == financialYearStartYear && w.ClosedAt == null && w.EndsAt >= now, cancellationToken);
    }

    public Task Add(TaxDeclarationWindow window, CancellationToken cancellationToken)
    {
        _db.TaxDeclarationWindows.Add(window);
        return Task.CompletedTask;
    }
}
