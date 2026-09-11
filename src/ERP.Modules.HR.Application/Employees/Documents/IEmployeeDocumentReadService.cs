namespace ERP.Modules.HR.Application.Employees.Documents;

public interface IEmployeeDocumentReadService
{
    Task<IReadOnlyList<EmployeeDocumentDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
