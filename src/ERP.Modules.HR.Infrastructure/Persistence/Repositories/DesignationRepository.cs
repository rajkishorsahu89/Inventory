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

    public Task<bool> ExistsByName(Guid tenantId, string name, CancellationToken cancellationToken)
        => _db.Designations.AnyAsync(d => d.TenantId == tenantId && d.Name == name, cancellationToken);

    public Task Add(Designation designation, CancellationToken cancellationToken)
    {
        _db.Designations.Add(designation);
        return Task.CompletedTask;
    }
}
