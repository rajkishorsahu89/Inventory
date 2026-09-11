using ERP.Modules.HR.Application.Employees.Documents;
using Microsoft.Extensions.Configuration;

namespace ERP.Modules.HR.Infrastructure.Documents;

// Local-disk storage for employee documents — the only implementation for now
// (no Azure Blob Storage account is configured in this repo, same situation as
// LoggingEmailSender before AzureEmailSender existed). File names on disk are
// always a fresh GUID, never the caller-supplied file name, so there is no path-
// traversal surface even though the caller-supplied extension feeds into it (the
// extension is already validated against an allowlist upstream in
// UploadEmployeeDocumentCommandValidator).
public class LocalEmployeeDocumentStorage : IEmployeeDocumentStorage
{
    private readonly string _root;

    public LocalEmployeeDocumentStorage(IConfiguration configuration)
    {
        var configured = configuration["EmployeeDocuments:StoragePath"];
        _root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "employee-documents")
            : configured;
    }

    public async Task<string> Save(Guid tenantId, Guid employeeId, string fileExtension, Stream content, CancellationToken cancellationToken)
    {
        var relativeDir = Path.Combine(tenantId.ToString("N"), employeeId.ToString("N"));
        var directory = Path.Combine(_root, relativeDir);
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{fileExtension}";
        var storageKey = Path.Combine(relativeDir, fileName).Replace('\\', '/');

        await using var fileStream = File.Create(Path.Combine(_root, storageKey));
        await content.CopyToAsync(fileStream, cancellationToken);

        return storageKey;
    }

    public Task<Stream> Open(string storageKey, CancellationToken cancellationToken)
    {
        var path = ResolvePath(storageKey);
        Stream stream = File.OpenRead(path);
        return Task.FromResult(stream);
    }

    public Task Delete(string storageKey, CancellationToken cancellationToken)
    {
        var path = ResolvePath(storageKey);
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    // storageKey only ever originates from Save() above (round-tripped through the
    // EmployeeDocument entity, never client input), so this resolution is safe —
    // GetFullPath still guards against surprises rather than trusting that blindly.
    private string ResolvePath(string storageKey)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, storageKey));
        var normalizedRoot = Path.GetFullPath(_root + Path.DirectorySeparatorChar);
        if (!fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Resolved storage path escapes the storage root.");

        return fullPath;
    }
}
