using ERP.Modules.Tax.Domain.ProofUploadWindows;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

public class ProofUploadWindowRepository : IProofUploadWindowRepository
{
    private readonly TaxDbContext _db;

    public ProofUploadWindowRepository(TaxDbContext db) => _db = db;

    public Task<ProofUploadWindow?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.ProofUploadWindows.SingleOrDefaultAsync(w => w.Id == id, cancellationToken);

    public Task<ProofUploadWindow?> GetActiveForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return _db.ProofUploadWindows
            .SingleOrDefaultAsync(w => w.FinancialYearStartYear == financialYearStartYear && w.ClosedAt == null && w.EndsAt >= now, cancellationToken);
    }

    public Task Add(ProofUploadWindow window, CancellationToken cancellationToken)
    {
        _db.ProofUploadWindows.Add(window);
        return Task.CompletedTask;
    }
}
