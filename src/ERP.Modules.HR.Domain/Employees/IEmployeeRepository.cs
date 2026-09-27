namespace ERP.Modules.HR.Domain.Employees;

// Port — no EF Core reference in this project (enforced by ERP.Architecture.Tests).
public interface IEmployeeRepository
{
    Task<Employee?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Employee employee, CancellationToken cancellationToken);

    // Drives the next EmployeeCode (CreateEmployeeCommandHandler) — tenant-scoped
    // via HrDbContext's query filter, same as every other query here. Employees are
    // never hard-deleted (only Offboarded), so this can't skip or reuse a number.
    Task<int> Count(CancellationToken cancellationToken);

    // Referenced by Delete handlers for Department/Designation/Branch — a master
    // record currently assigned to an employee can't be deleted out from under
    // them (it would just leave the assignment pointing at nothing).
    Task<bool> AnyWithDepartmentId(Guid departmentId, CancellationToken cancellationToken);
    Task<bool> AnyWithDesignationId(Guid designationId, CancellationToken cancellationToken);
    Task<bool> AnyWithBranchId(Guid branchId, CancellationToken cancellationToken);
    Task<bool> AnyWithShiftId(Guid shiftId, CancellationToken cancellationToken);

    // For PublishSurveyCommandHandler — resolves who should be notified a
    // survey was published, using the same "null on either side means no
    // restriction on that dimension" semantics as
    // SurveyReadService.GetActiveForEmployee. Only employees with a linked
    // login are returned since there's nothing to notify otherwise.
    Task<IReadOnlyList<Guid>> GetLinkedUserIdsForAudience(Guid? departmentId, Guid? branchId, CancellationToken cancellationToken);
}
