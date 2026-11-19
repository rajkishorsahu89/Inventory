using ERP.Modules.Finance.Application;
using Microsoft.Extensions.Configuration;

namespace ERP.Modules.Finance.Infrastructure;

public class LocalExpenseAttachmentStorage : IExpenseAttachmentStorage
{
    private readonly string _root;

    public LocalExpenseAttachmentStorage(IConfiguration configuration)
    {
        var configured = configuration["ExpenseAttachments:StoragePath"];
        _root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "expense-attachments")
            : configured;
    }

    public async Task<string> Save(Guid tenantId, Guid claimId, string fileExtension, Stream content, CancellationToken ct)
    {
        var relativeDir = Path.Combine(tenantId.ToString("N"), claimId.ToString("N"));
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
        var fullPath = Path.GetFullPath(Path.Combine(_root, storageKey));
        var normalizedRoot = Path.GetFullPath(_root + Path.DirectorySeparatorChar);
        if (!fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Resolved storage path escapes the storage root.");
        Stream stream = File.OpenRead(fullPath);
        return Task.FromResult(stream);
    }
}
