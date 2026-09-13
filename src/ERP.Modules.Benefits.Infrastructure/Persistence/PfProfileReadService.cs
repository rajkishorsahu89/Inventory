using ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;
using ERP.Modules.Benefits.Domain.PfProfiles;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence;

public class PfProfileReadService : IPfProfileReadService
{
    private readonly BenefitsDbContext _db;

    public PfProfileReadService(BenefitsDbContext db)
    {
        _db = db;
    }

    // Most recent row for the employee, active or not — an opted-out employee
    // should still show their (now inactive) profile rather than disappear, so
    // the UI can display "Opted out" instead of a bare "Not enrolled".
    public Task<PfProfileDto?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => Project(_db.EmployeePfProfiles
                .Where(p => p.EmployeeId == employeeId)
                .OrderByDescending(p => p.EffectiveFrom))
            .FirstOrDefaultAsync(cancellationToken);

    // One row per employee — their latest profile (active or most-recently
    // opted-out), not their full enrollment history.
    public async Task<IReadOnlyList<PfProfileDto>> GetAll(CancellationToken cancellationToken)
    {
        var latest = _db.EmployeePfProfiles
            .GroupBy(p => p.EmployeeId)
            .Select(g => new { EmployeeId = g.Key, EffectiveFrom = g.Max(p => p.EffectiveFrom) });

        var query =
            from p in _db.EmployeePfProfiles
            join l in latest on new { p.EmployeeId, p.EffectiveFrom } equals new { l.EmployeeId, l.EffectiveFrom }
            orderby p.EffectiveFrom descending
            select p;

        return await Project(query).ToListAsync(cancellationToken);
    }

    private static IQueryable<PfProfileDto> Project(IQueryable<EmployeePfProfile> source)
        => source.AsNoTracking().Select(p => new PfProfileDto(p.Id, p.EmployeeId, p.Uan, p.PfApplicable, p.PensionApplicable, p.VoluntaryPfPercentage, p.EffectiveFrom, p.EffectiveTo));
}
