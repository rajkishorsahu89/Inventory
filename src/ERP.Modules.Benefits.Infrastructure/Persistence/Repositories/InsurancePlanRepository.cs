using ERP.Modules.Benefits.Domain.InsurancePlans;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Repositories;

public class InsurancePlanRepository : IInsurancePlanRepository
{
    private readonly BenefitsDbContext _db;

    public InsurancePlanRepository(BenefitsDbContext db)
    {
        _db = db;
    }

    public Task<InsurancePlan?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.InsurancePlans.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<bool> ExistsByName(Guid tenantId, string name, Guid? excludeId, CancellationToken cancellationToken)
        => _db.InsurancePlans.AnyAsync(p => p.TenantId == tenantId && p.Name == name && p.Id != excludeId, cancellationToken);

    public Task Add(InsurancePlan plan, CancellationToken cancellationToken)
    {
        _db.InsurancePlans.Add(plan);
        return Task.CompletedTask;
    }
}
