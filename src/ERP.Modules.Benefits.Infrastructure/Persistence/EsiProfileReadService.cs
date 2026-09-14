using ERP.Modules.Benefits.Application.EsiProfiles.GetEsiProfile;
using ERP.Modules.Benefits.Domain.EsiProfiles;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence;

public class EsiProfileReadService : IEsiProfileReadService
{
    private readonly BenefitsDbContext _db;

    public EsiProfileReadService(BenefitsDbContext db)
    {
        _db = db;
    }

    // Most recent row for the employee, active or not — an opted-out employee
    // should still show their (now inactive) profile rather than disappear, so
    // the UI can display "Opted out" instead of a bare "Not enrolled".
    public Task<EsiProfileDto?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => Project(_db.EmployeeEsiProfiles
                .Where(p => p.EmployeeId == employeeId)
                .OrderByDescending(p => p.EffectiveFrom))
            .FirstOrDefaultAsync(cancellationToken);

    // One row per employee — their latest profile (active or most-recently
    // opted-out), not their full enrollment history.
    public async Task<IReadOnlyList<EsiProfileDto>> GetAll(CancellationToken cancellationToken)
    {
        var latest = _db.EmployeeEsiProfiles
            .GroupBy(p => p.EmployeeId)
            .Select(g => new { EmployeeId = g.Key, EffectiveFrom = g.Max(p => p.EffectiveFrom) });

        var query =
            from p in _db.EmployeeEsiProfiles
            join l in latest on new { p.EmployeeId, p.EffectiveFrom } equals new { l.EmployeeId, l.EffectiveFrom }
            orderby p.EffectiveFrom descending
            select p;

        return await Project(query).ToListAsync(cancellationToken);
    }

    private static IQueryable<EsiProfileDto> Project(IQueryable<EmployeeEsiProfile> source)
        => source.AsNoTracking().Select(p => new EsiProfileDto(p.Id, p.EmployeeId, p.EsiNumber, p.EsiApplicable, p.EffectiveFrom, p.EffectiveTo));
}
