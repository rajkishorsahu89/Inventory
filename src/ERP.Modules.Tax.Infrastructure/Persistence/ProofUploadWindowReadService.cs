using ERP.Modules.Tax.Application.ProofUploadWindows;
using ERP.Modules.Tax.Domain.ProofUploadWindows;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class ProofUploadWindowReadService : IProofUploadWindowReadService
{
    private readonly TaxDbContext _db;

    public ProofUploadWindowReadService(TaxDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProofUploadWindowDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.ProofUploadWindows.AsNoTracking().OrderByDescending(w => w.OpenedAt))
            .ToListAsync(cancellationToken);

    public async Task<ProofUploadWindowDto?> GetActiveForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return await Project(_db.ProofUploadWindows.AsNoTracking()
                .Where(w => w.FinancialYearStartYear == financialYearStartYear && w.ClosedAt == null && w.EndsAt >= now))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static IQueryable<ProofUploadWindowDto> Project(IQueryable<ProofUploadWindow> query)
        => query.Select(w => new ProofUploadWindowDto(
            w.Id, w.FinancialYearStartYear, w.OpenedAt, w.OpenedBy,
            w.StartsAt, w.EndsAt, w.ClosedAt, w.ClosedBy, w.IsOpen));
}
