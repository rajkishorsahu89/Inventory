using Microsoft.Extensions.Configuration;

namespace ERP.Platform.Documents;

// Local-disk storage for org-wide documents — same reasoning and shape as
// ERP.Modules.HR.Infrastructure.Documents.LocalEmployeeDocumentStorage (no Azure
// Blob Storage account configured in this repo). File names on disk are always a
// fresh GUID, never the caller-supplied file name, so there is no path-traversal
// surface even though the caller-supplied extension feeds into it (validated
// against an allowlist upstream, same as the employee-document upload path).
public class LocalOrganisationDocumentStorage : IOrganisationDocumentStorage
{
    private readonly string _root;

    public LocalOrganisationDocumentStorage(IConfiguration configuration)
    {
        var configured = configuration["OrganisationDocuments:StoragePath"];
        _root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "organisation-documents")
            : configured;
    }

    public async Task<string> Save(Guid tenantId, string fileExtension, Stream content, CancellationToken cancellationToken)
    {
        var relativeDir = tenantId.ToString("N");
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
    // OrganisationDocument entity, never client input), so this resolution is
    // safe — GetFullPath still guards against surprises rather than trusting that
    // blindly.
    private string ResolvePath(string storageKey)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, storageKey));
        var normalizedRoot = Path.GetFullPath(_root + Path.DirectorySeparatorChar);
        if (!fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Resolved storage path escapes the storage root.");

        return fullPath;
    }
}
