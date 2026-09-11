namespace ERP.Modules.HR.Domain.Employees.Documents;

public interface IEmployeeDocumentRepository
{
    Task Add(EmployeeDocument document, CancellationToken cancellationToken);

    Task<EmployeeDocument?> GetById(Guid id, CancellationToken cancellationToken);

    Task Remove(EmployeeDocument document, CancellationToken cancellationToken);
}
