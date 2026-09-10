using ERP.Modules.Tax.Application;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly TaxDbContext _db;

    public UnitOfWork(TaxDbContext db)
    {
        _db = db;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => _db.SaveChangesAsync(cancellationToken);
}
