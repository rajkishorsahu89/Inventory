using ERP.Modules.Benefits.Application.InsurancePlans;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence;

public class PlanReadService : IPlanReadService
{
    private readonly BenefitsDbContext _db;

    public PlanReadService(BenefitsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PlanDto>> GetAll(CancellationToken cancellationToken)
        => await _db.InsurancePlans
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new PlanDto(p.Id, p.Name, p.Provider, p.Type.ToString(), p.CoverageAmount, p.MonthlyPremium, p.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PlanDto>> GetActive(CancellationToken cancellationToken)
        => await _db.InsurancePlans
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new PlanDto(p.Id, p.Name, p.Provider, p.Type.ToString(), p.CoverageAmount, p.MonthlyPremium, p.IsActive))
            .ToListAsync(cancellationToken);

    public Task<PlanDto?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.InsurancePlans
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PlanDto(p.Id, p.Name, p.Provider, p.Type.ToString(), p.CoverageAmount, p.MonthlyPremium, p.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
}
