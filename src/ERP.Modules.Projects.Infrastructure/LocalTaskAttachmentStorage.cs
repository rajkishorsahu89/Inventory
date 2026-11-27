using ERP.Modules.Projects.Application.Attachments;
using Microsoft.Extensions.Configuration;

namespace ERP.Modules.Projects.Infrastructure;

public class LocalTaskAttachmentStorage : ITaskAttachmentStorage
{
    private readonly string _root;

    public LocalTaskAttachmentStorage(IConfiguration configuration)
    {
        var configured = configuration["TaskAttachments:StoragePath"];
        _root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "task-attachments")
            : configured;
    }

    public async Task<string> Save(Guid tenantId, Guid taskId, string fileName, string contentType, Stream content, CancellationToken ct)
    {
        var relativeDir = Path.Combine(tenantId.ToString("N"), taskId.ToString("N"));
        var directory = Path.Combine(_root, relativeDir);
        Directory.CreateDirectory(directory);

        var extension = Path.GetExtension(fileName);
        var storageKey = Path.Combine(relativeDir, $"{Guid.NewGuid():N}{extension}").Replace('\\', '/');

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

    public Task Delete(string storageKey, CancellationToken ct)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, storageKey));
        var normalizedRoot = Path.GetFullPath(_root + Path.DirectorySeparatorChar);
        if (!fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Resolved storage path escapes the storage root.");
        if (File.Exists(fullPath)) File.Delete(fullPath);
        return Task.CompletedTask;
    }
}
