using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.JobHistory;

// An append-only audit trail of an employee's org placement over time — one row
// per change to department/designation/manager, plus one on joining. Never
// updated or deleted after creation; Record() is called by the Employee
// create/update handlers whenever those fields actually change, not on every save.
public class EmployeeJobHistory : Entity
{
    public Guid EmployeeId { get; private set; }
    public DateOnly EffectiveDate { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? DesignationId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? ManagerId { get; private set; }
    public string ChangeReason { get; private set; } = null!;

    private EmployeeJobHistory()
    {
        // EF Core
    }

    public static EmployeeJobHistory Record(
        Guid tenantId,
        Guid employeeId,
        DateOnly effectiveDate,
        Guid? departmentId,
        Guid? designationId,
        Guid? branchId,
        Guid? managerId,
        string changeReason)
    {
        if (string.IsNullOrWhiteSpace(changeReason))
            throw new DomainException("A change reason is required for a job history entry.");

        return new EmployeeJobHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            EffectiveDate = effectiveDate,
            DepartmentId = departmentId,
            DesignationId = designationId,
            BranchId = branchId,
            ManagerId = managerId,
            ChangeReason = changeReason
        };
    }
}
