namespace ERP.Modules.HR.Application.Employees.Documents;

// Storage key is always server-generated (never derived from the caller-supplied
// file name) and is opaque to callers — it is only ever round-tripped through the
// EmployeeDocument entity, never accepted as client input, so there is no path-
// traversal surface on Open/Delete.
public interface IEmployeeDocumentStorage
{
    Task<string> Save(Guid tenantId, Guid employeeId, string fileExtension, Stream content, CancellationToken cancellationToken);

    Task<Stream> Open(string storageKey, CancellationToken cancellationToken);

    Task Delete(string storageKey, CancellationToken cancellationToken);
}
