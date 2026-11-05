using ERP.Modules.HR.Application.Recruitment.DocumentRequests;
using Microsoft.Extensions.Configuration;

namespace ERP.Modules.HR.Infrastructure.Documents;

public class LocalCandidateDocumentStorage : ICandidateDocumentStorage
{
    private readonly string _root;

    public LocalCandidateDocumentStorage(IConfiguration configuration)
    {
        var configured = configuration["CandidateDocuments:StoragePath"];
        _root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "candidate-documents")
            : configured;
    }

    public async Task<string> Save(Guid tenantId, Guid candidateId, string fileExtension, Stream content, CancellationToken cancellationToken)
    {
        var relativeDir = Path.Combine(tenantId.ToString("N"), candidateId.ToString("N"));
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

    private string ResolvePath(string storageKey)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, storageKey));
        var normalizedRoot = Path.GetFullPath(_root + Path.DirectorySeparatorChar);
        if (!fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Resolved storage path escapes the storage root.");

        return fullPath;
    }
}
