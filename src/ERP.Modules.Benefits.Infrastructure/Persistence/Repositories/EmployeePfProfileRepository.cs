using ERP.Modules.Benefits.Domain.PfProfiles;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Repositories;

public class EmployeePfProfileRepository : IEmployeePfProfileRepository
{
    private readonly BenefitsDbContext _db;

    public EmployeePfProfileRepository(BenefitsDbContext db)
    {
        _db = db;
    }

    public Task<EmployeePfProfile?> GetActiveByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => _db.EmployeePfProfiles.SingleOrDefaultAsync(p => p.EmployeeId == employeeId && p.EffectiveTo == null, cancellationToken);

    public async Task<IReadOnlyList<EmployeePfProfile>> GetActiveForTenant(CancellationToken cancellationToken)
        => await _db.EmployeePfProfiles.Where(p => p.EffectiveTo == null).ToListAsync(cancellationToken);

    public Task Add(EmployeePfProfile profile, CancellationToken cancellationToken)
    {
        _db.EmployeePfProfiles.Add(profile);
        return Task.CompletedTask;
    }
}
