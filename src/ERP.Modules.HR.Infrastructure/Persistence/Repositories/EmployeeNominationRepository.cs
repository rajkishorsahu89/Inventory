using ERP.Modules.HR.Domain.EmployeeNominations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class EmployeeNominationRepository : IEmployeeNominationRepository
{
    private readonly HrDbContext _db;

    public EmployeeNominationRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(EmployeeNomination nomination, CancellationToken cancellationToken)
    {
        _db.EmployeeNominations.Add(nomination);
        return Task.CompletedTask;
    }

    public Task<EmployeeNomination?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.EmployeeNominations.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public Task Delete(EmployeeNomination nomination, CancellationToken cancellationToken)
    {
        _db.EmployeeNominations.Remove(nomination);
        return Task.CompletedTask;
    }
}
