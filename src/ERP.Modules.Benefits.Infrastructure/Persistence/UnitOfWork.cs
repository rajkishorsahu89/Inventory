using ERP.Modules.Benefits.Application;

namespace ERP.Modules.Benefits.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly BenefitsDbContext _db;

    public UnitOfWork(BenefitsDbContext db)
    {
        _db = db;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => _db.SaveChangesAsync(cancellationToken);
}
