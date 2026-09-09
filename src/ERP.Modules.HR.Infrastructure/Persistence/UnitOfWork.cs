using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly HrDbContext _db;

    public UnitOfWork(HrDbContext db)
    {
        _db = db;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => _db.SaveChangesAsync(cancellationToken);
}
