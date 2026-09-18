using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Employees.Documents;

// A file (ID proof, contract, resume, certificate, ...) attached to an employee
// record. The entity only ever stores metadata plus an opaque StorageKey — never
// the caller-supplied file name as a path — so where the bytes actually live is
// entirely the storage layer's concern (see IEmployeeDocumentStorage).
public class EmployeeDocument : Entity
{
    public const long MaxSizeBytes = 10 * 1024 * 1024;

    public Guid EmployeeId { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public EmployeeDocumentCategory Category { get; private set; }
    public string StorageKey { get; private set; } = null!;
    public Guid UploadedByUserId { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }
    public bool RequiresSignature { get; private set; }
    public DateTimeOffset? SignedAt { get; private set; }
    public Guid? SignedByUserId { get; private set; }
    public string? SignatureName { get; private set; }

    private EmployeeDocument()
    {
        // EF Core
    }

    public static EmployeeDocument Upload(
        Guid tenantId,
        Guid employeeId,
        string fileName,
        string contentType,
        long sizeBytes,
        EmployeeDocumentCategory category,
        string storageKey,
        Guid uploadedByUserId,
        bool requiresSignature = false)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainException("File name is required.");
        if (sizeBytes <= 0)
            throw new DomainException("The uploaded file is empty.");
        if (sizeBytes > MaxSizeBytes)
            throw new DomainException("Files larger than 10 MB are not allowed.");
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new DomainException("Storage key is required.");

        return new EmployeeDocument
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            FileName = fileName.Length > 255 ? fileName[..255] : fileName,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Category = category,
            StorageKey = storageKey,
            UploadedByUserId = uploadedByUserId,
            UploadedAt = DateTimeOffset.UtcNow,
            RequiresSignature = requiresSignature
        };
    }

    // A typed-name attestation, not a cryptographic/legal signature — this simply
    // records that the employee acknowledged the document, mirroring how
    // OnboardingTask/OffboardingTask record a "CompletedAt/CompletedByUserId"
    // audit trail for a one-way state transition.
    public void Sign(Guid signedByUserId, string signatureName)
    {
        if (!RequiresSignature)
            throw new DomainException("This document does not require a signature.");
        if (SignedAt is not null)
            throw new DomainException("This document has already been signed.");
        if (string.IsNullOrWhiteSpace(signatureName))
            throw new DomainException("Type your full name to sign.");

        SignedAt = DateTimeOffset.UtcNow;
        SignedByUserId = signedByUserId;
        SignatureName = signatureName.Length > 255 ? signatureName[..255] : signatureName.Trim();
    }
}
