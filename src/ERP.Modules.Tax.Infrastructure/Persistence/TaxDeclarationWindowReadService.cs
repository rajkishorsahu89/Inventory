using ERP.Modules.Tax.Application.TaxDeclarationWindows;
using ERP.Modules.Tax.Domain.TaxDeclarationWindows;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class TaxDeclarationWindowReadService : ITaxDeclarationWindowReadService
{
    private readonly TaxDbContext _db;

    public TaxDeclarationWindowReadService(TaxDbContext db)
    {
        _db = db;
    }

    public async Task<TaxDeclarationWindowDto?> GetActiveForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var window = await _db.TaxDeclarationWindows.AsNoTracking()
            .SingleOrDefaultAsync(w => w.FinancialYearStartYear == financialYearStartYear && w.ClosedAt == null && w.EndsAt >= now, cancellationToken);
        return window is null ? null : Project(window);
    }

    public async Task<IReadOnlyList<TaxDeclarationWindowDto>> GetAll(CancellationToken cancellationToken)
    {
        var windows = await _db.TaxDeclarationWindows.AsNoTracking()
            .OrderByDescending(w => w.OpenedAt)
            .ToListAsync(cancellationToken);
        return windows.Select(Project).ToList();
    }

    private static TaxDeclarationWindowDto Project(TaxDeclarationWindow w)
        => new(w.Id, w.FinancialYearStartYear, w.OpenedAt, w.OpenedBy, w.StartsAt, w.EndsAt, w.ClosedAt, w.ClosedBy, w.IsOpen);
}
