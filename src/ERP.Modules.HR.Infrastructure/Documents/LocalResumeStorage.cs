using ERP.Modules.HR.Application.Recruitment.Candidates;
using Microsoft.Extensions.Configuration;

namespace ERP.Modules.HR.Infrastructure.Documents;

// Local-disk storage for candidate resumes — same mechanics as
// LocalEmployeeDocumentStorage (fresh GUID file name, never the caller-supplied
// one) but its own root directory, since candidates are a separate retention
// concern from employee documents.
public class LocalResumeStorage : IResumeStorage
{
    private readonly string _root;

    public LocalResumeStorage(IConfiguration configuration)
    {
        var configured = configuration["CandidateResumes:StoragePath"];
        _root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "candidate-resumes")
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

    // storageKey only ever originates from Save() above (round-tripped through the
    // Candidate entity, never client input), so this resolution is safe — GetFullPath
    // still guards against surprises rather than trusting that blindly.
    private string ResolvePath(string storageKey)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, storageKey));
        var normalizedRoot = Path.GetFullPath(_root + Path.DirectorySeparatorChar);
        if (!fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Resolved storage path escapes the storage root.");

        return fullPath;
    }
}
