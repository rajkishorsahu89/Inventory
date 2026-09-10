using ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence;

public class PfProfileReadService : IPfProfileReadService
{
    private readonly BenefitsDbContext _db;

    public PfProfileReadService(BenefitsDbContext db)
    {
        _db = db;
    }

    public Task<PfProfileDto?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => _db.EmployeePfProfiles
            .AsNoTracking()
            .Where(p => p.EmployeeId == employeeId)
            .Select(p => new PfProfileDto(p.Id, p.EmployeeId, p.Uan, p.PfApplicable, p.PensionApplicable, p.VoluntaryPfPercentage, p.EffectiveFrom, p.EffectiveTo))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PfProfileDto>> GetAll(CancellationToken cancellationToken)
        => await _db.EmployeePfProfiles
            .AsNoTracking()
            .OrderByDescending(p => p.EffectiveFrom)
            .Select(p => new PfProfileDto(p.Id, p.EmployeeId, p.Uan, p.PfApplicable, p.PensionApplicable, p.VoluntaryPfPercentage, p.EffectiveFrom, p.EffectiveTo))
            .ToListAsync(cancellationToken);
}
