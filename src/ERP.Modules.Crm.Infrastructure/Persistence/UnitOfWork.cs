using ERP.Modules.Crm.Application;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly CrmDbContext _db;

    public UnitOfWork(CrmDbContext db)
    {
        _db = db;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => _db.SaveChangesAsync(cancellationToken);
}
