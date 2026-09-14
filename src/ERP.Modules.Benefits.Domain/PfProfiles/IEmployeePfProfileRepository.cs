namespace ERP.Modules.Benefits.Domain.PfProfiles;

public interface IEmployeePfProfileRepository
{
    // The currently active enrollment (EffectiveTo still null) — not "the only
    // row", now that an employee can opt out and later re-enrol.
    Task<EmployeePfProfile?> GetActiveByEmployeeId(Guid employeeId, CancellationToken cancellationToken);

    // Needed by the PF ECR export (all currently-enrolled employees for a wage
    // month), not just one employee at a time.
    Task<IReadOnlyList<EmployeePfProfile>> GetActiveForTenant(CancellationToken cancellationToken);

    Task Add(EmployeePfProfile profile, CancellationToken cancellationToken);
}
