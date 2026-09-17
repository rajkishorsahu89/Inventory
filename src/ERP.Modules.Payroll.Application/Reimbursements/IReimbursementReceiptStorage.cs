namespace ERP.Modules.Payroll.Application.Reimbursements;

// Storage key is always server-generated (never derived from the caller-supplied
// file name) and is opaque to callers — it is only ever round-tripped through the
// ReimbursementReceipt entity, never accepted as client input, so there is no
// path-traversal surface on Open/Delete. Mirrors IEmployeeDocumentStorage.
public interface IReimbursementReceiptStorage
{
    Task<string> Save(Guid tenantId, Guid claimId, string fileExtension, Stream content, CancellationToken cancellationToken);

    Task<Stream> Open(string storageKey, CancellationToken cancellationToken);

    Task Delete(string storageKey, CancellationToken cancellationToken);
}
