using ERP.Modules.Benefits.Domain.EsiProfiles;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Repositories;

public class EmployeeEsiProfileRepository : IEmployeeEsiProfileRepository
{
    private readonly BenefitsDbContext _db;

    public EmployeeEsiProfileRepository(BenefitsDbContext db)
    {
        _db = db;
    }

    public Task<EmployeeEsiProfile?> GetActiveByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => _db.EmployeeEsiProfiles.SingleOrDefaultAsync(p => p.EmployeeId == employeeId && p.EffectiveTo == null, cancellationToken);

    public async Task<IReadOnlyList<EmployeeEsiProfile>> GetActiveForTenant(CancellationToken cancellationToken)
        => await _db.EmployeeEsiProfiles.Where(p => p.EffectiveTo == null).ToListAsync(cancellationToken);

    public Task Add(EmployeeEsiProfile profile, CancellationToken cancellationToken)
    {
        _db.EmployeeEsiProfiles.Add(profile);
        return Task.CompletedTask;
    }
}
