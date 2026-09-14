namespace ERP.Modules.Benefits.Domain.EsiProfiles;

public interface IEmployeeEsiProfileRepository
{
    // The currently active enrollment (EffectiveTo still null) — not "the only
    // row", now that an employee can opt out and later re-enrol.
    Task<EmployeeEsiProfile?> GetActiveByEmployeeId(Guid employeeId, CancellationToken cancellationToken);

    // Needed by the ESI Return export (all currently-enrolled employees for a
    // period), not just one employee at a time.
    Task<IReadOnlyList<EmployeeEsiProfile>> GetActiveForTenant(CancellationToken cancellationToken);

    Task Add(EmployeeEsiProfile profile, CancellationToken cancellationToken);
}
