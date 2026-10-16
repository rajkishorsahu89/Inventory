namespace ERP.Modules.Purchasing.Application;

// Storage key is always server-generated (never derived from the caller-supplied
// file name) so there is no path-traversal surface on Open/Delete.
public interface ISupplierInvoiceAttachmentStorage
{
    Task<string> Save(Guid tenantId, Guid invoiceId, string fileExtension, Stream content, CancellationToken ct);
    Task<Stream> Open(string storageKey, CancellationToken ct);
    Task Delete(string storageKey, CancellationToken ct);
}
