using ERP.Modules.Purchasing.Application;
using Microsoft.Extensions.Configuration;

namespace ERP.Modules.Purchasing.Infrastructure;

// Mirrors LocalReimbursementReceiptStorage — file names on disk are always a fresh
// GUID so the caller-supplied extension is the only part that feeds in, and it is
// validated upstream against an allowlist before this is called.
public class LocalSupplierInvoiceAttachmentStorage : ISupplierInvoiceAttachmentStorage
{
    private readonly string _root;

    public LocalSupplierInvoiceAttachmentStorage(IConfiguration configuration)
    {
        var configured = configuration["SupplierInvoiceAttachments:StoragePath"];
        _root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "supplier-invoice-attachments")
            : configured;
    }

    public async Task<string> Save(Guid tenantId, Guid invoiceId, string fileExtension, Stream content, CancellationToken ct)
    {
        var relativeDir = Path.Combine(tenantId.ToString("N"), invoiceId.ToString("N"));
        var directory = Path.Combine(_root, relativeDir);
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{fileExtension}";
        var storageKey = Path.Combine(relativeDir, fileName).Replace('\\', '/');

        await using var fileStream = File.Create(Path.Combine(_root, storageKey));
        await content.CopyToAsync(fileStream, ct);

        return storageKey;
    }

    public Task<Stream> Open(string storageKey, CancellationToken ct)
    {
        var path = ResolvePath(storageKey);
        Stream stream = File.OpenRead(path);
        return Task.FromResult(stream);
    }

    public Task Delete(string storageKey, CancellationToken ct)
    {
        var path = ResolvePath(storageKey);
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    private string ResolvePath(string storageKey)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, storageKey));
        var normalizedRoot = Path.GetFullPath(_root + Path.DirectorySeparatorChar);
        if (!fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Resolved storage path escapes the storage root.");
        return fullPath;
    }
}
