using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Documents;

// An org-wide file (policy, template, contract, ...) visible to every tenant
// user — distinct from EmployeeDocument, which is scoped to one employee record.
// Same "metadata plus an opaque StorageKey, never the caller-supplied file name as
// a path" shape as that type; see IOrganisationDocumentStorage for why.
public class OrganisationDocument
{
    public const long MaxSizeBytes = 10 * 1024 * 1024;

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public OrganisationDocumentCategory Category { get; private set; }
    public string StorageKey { get; private set; } = null!;
    public Guid UploadedByUserId { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }

    // Every version in a document's history shares the same RootDocumentId — the
    // very first upload's own Id. VersionNumber starts at 1 and increments by one
    // per replace; "the current version" is simply whichever row for a given
    // RootDocumentId has the highest VersionNumber (see
    // OrganisationDocumentService.GetAll's grouping). A plain, never-replaced
    // upload is its own one-row history: RootDocumentId == Id, VersionNumber == 1.
    public Guid RootDocumentId { get; private set; }
    public int VersionNumber { get; private set; }

    private OrganisationDocument()
    {
        // EF Core
    }

    public static OrganisationDocument Upload(
        Guid tenantId,
        string fileName,
        string contentType,
        long sizeBytes,
        OrganisationDocumentCategory category,
        string storageKey,
        Guid uploadedByUserId,
        OrganisationDocument? previousVersion = null)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainException("File name is required.");
        if (sizeBytes <= 0)
            throw new DomainException("The uploaded file is empty.");
        if (sizeBytes > MaxSizeBytes)
            throw new DomainException("Files larger than 10 MB are not allowed.");
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new DomainException("Storage key is required.");

        var id = Guid.NewGuid();
        return new OrganisationDocument
        {
            Id = id,
            TenantId = tenantId,
            FileName = fileName.Length > 255 ? fileName[..255] : fileName,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Category = category,
            StorageKey = storageKey,
            UploadedByUserId = uploadedByUserId,
            UploadedAt = DateTimeOffset.UtcNow,
            RootDocumentId = previousVersion?.RootDocumentId ?? id,
            VersionNumber = (previousVersion?.VersionNumber ?? 0) + 1
        };
    }
}
