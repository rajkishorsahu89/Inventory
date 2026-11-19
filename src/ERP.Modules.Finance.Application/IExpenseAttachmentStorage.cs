namespace ERP.Modules.Finance.Application;

public interface IExpenseAttachmentStorage
{
    Task<string> Save(Guid tenantId, Guid claimId, string fileExtension, Stream content, CancellationToken ct);
    Task<Stream> Open(string storageKey, CancellationToken ct);
}
