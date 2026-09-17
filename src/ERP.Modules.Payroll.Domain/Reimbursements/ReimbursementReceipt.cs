using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.Reimbursements;

// A receipt (bill/invoice scan or photo) attached to a reimbursement claim as
// proof of expense. Mirrors ERP.Modules.HR.Domain.Employees.Documents.EmployeeDocument
// — metadata plus an opaque StorageKey only; where the bytes actually live is
// entirely the storage layer's concern (see IReimbursementReceiptStorage).
public class ReimbursementReceipt : Entity
{
    public const long MaxSizeBytes = 10 * 1024 * 1024;

    public Guid ClaimId { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public string StorageKey { get; private set; } = null!;
    public Guid UploadedByUserId { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }

    private ReimbursementReceipt()
    {
        // EF Core
    }

    public static ReimbursementReceipt Upload(
        Guid tenantId,
        Guid claimId,
        string fileName,
        string contentType,
        long sizeBytes,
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

        return new ReimbursementReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ClaimId = claimId,
            FileName = fileName.Length > 255 ? fileName[..255] : fileName,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            StorageKey = storageKey,
            UploadedByUserId = uploadedByUserId,
            UploadedAt = DateTimeOffset.UtcNow
        };
    }
}
