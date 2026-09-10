namespace ERP.Modules.HR.Application.Employees.JobHistory;

public interface IEmployeeJobHistoryReadService
{
    Task<IReadOnlyList<EmployeeJobHistoryDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
