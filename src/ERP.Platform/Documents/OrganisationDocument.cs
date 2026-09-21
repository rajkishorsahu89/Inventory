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
        Guid uploadedByUserId)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainException("File name is required.");
        if (sizeBytes <= 0)
            throw new DomainException("The uploaded file is empty.");
        if (sizeBytes > MaxSizeBytes)
            throw new DomainException("Files larger than 10 MB are not allowed.");
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new DomainException("Storage key is required.");

        return new OrganisationDocument
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FileName = fileName.Length > 255 ? fileName[..255] : fileName,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Category = category,
            StorageKey = storageKey,
            UploadedByUserId = uploadedByUserId,
            UploadedAt = DateTimeOffset.UtcNow
        };
    }
}
