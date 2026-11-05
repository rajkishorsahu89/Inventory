namespace ERP.Modules.Payroll.Domain.SalaryStructures;

public interface ISalaryStructureRepository
{
    // The structure currently in effect (latest EffectiveFrom that has already
    // arrived) — not "the only row", now that an employee can have a history of
    // revisions.
    Task<SalaryStructure?> GetCurrentByEmployeeId(Guid employeeId, CancellationToken cancellationToken);
    Task<bool> ExistsForEmployeeAndDate(Guid employeeId, DateOnly effectiveFrom, CancellationToken cancellationToken);
    Task<SalaryStructure?> GetByEmployeeAndDate(Guid employeeId, DateOnly effectiveFrom, CancellationToken cancellationToken);
    Task Add(SalaryStructure salaryStructure, CancellationToken cancellationToken);
    Task Delete(SalaryStructure salaryStructure, CancellationToken cancellationToken);
}
