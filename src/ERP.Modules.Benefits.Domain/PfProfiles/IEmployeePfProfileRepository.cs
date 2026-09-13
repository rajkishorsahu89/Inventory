namespace ERP.Modules.Benefits.Domain.PfProfiles;

public interface IEmployeePfProfileRepository
{
    // The currently active enrollment (EffectiveTo still null) — not "the only
    // row", now that an employee can opt out and later re-enrol.
    Task<EmployeePfProfile?> GetActiveByEmployeeId(Guid employeeId, CancellationToken cancellationToken);
    Task Add(EmployeePfProfile profile, CancellationToken cancellationToken);
}
