using ERP.Modules.Payroll.Application;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly PayrollDbContext _db;

    public UnitOfWork(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => _db.SaveChangesAsync(cancellationToken);
}
