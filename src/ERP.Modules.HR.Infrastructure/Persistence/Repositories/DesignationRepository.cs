using ERP.Modules.HR.Domain.Designations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class DesignationRepository : IDesignationRepository
{
    private readonly HrDbContext _db;

    public DesignationRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Designation?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Designations.SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<bool> ExistsByName(Guid tenantId, string name, Guid? excludeId, CancellationToken cancellationToken)
        => _db.Designations.AnyAsync(d => d.TenantId == tenantId && d.Name == name && d.Id != excludeId, cancellationToken);

    public Task Add(Designation designation, CancellationToken cancellationToken)
    {
        _db.Designations.Add(designation);
        return Task.CompletedTask;
    }

    public Task Remove(Designation designation, CancellationToken cancellationToken)
    {
        _db.Designations.Remove(designation);
        return Task.CompletedTask;
    }
}
