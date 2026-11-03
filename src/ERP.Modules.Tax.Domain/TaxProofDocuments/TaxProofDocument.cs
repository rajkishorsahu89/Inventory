namespace ERP.Modules.Tax.Domain.TaxProofDocuments;

public enum ProofDocumentReviewStatus { Pending, Accepted, Rejected, ResubmissionRequired }

public class TaxProofDocument
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public int FinancialYearStartYear { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public byte[] FileContent { get; private set; } = [];
    public DateTime UploadedAt { get; private set; }
    public Guid UploadedBy { get; private set; }
    public int? Month { get; private set; }
    public int? Year { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public ProofDocumentReviewStatus ReviewStatus { get; private set; } = ProofDocumentReviewStatus.Pending;
    public Guid? ReviewedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? RejectionNote { get; private set; }

    private TaxProofDocument() { }

    public void UpdateReferenceNumber(string? referenceNumber)
    {
        ReferenceNumber = referenceNumber;
    }

    public void Accept(Guid reviewedByUserId)
    {
        ReviewStatus = ProofDocumentReviewStatus.Accepted;
        ReviewedByUserId = reviewedByUserId;
        ReviewedAt = DateTime.UtcNow;
        RejectionNote = null;
    }

    public void Reject(Guid reviewedByUserId, string? note)
    {
        ReviewStatus = ProofDocumentReviewStatus.Rejected;
        ReviewedByUserId = reviewedByUserId;
        ReviewedAt = DateTime.UtcNow;
        RejectionNote = note;
    }

    public void RequestResubmit(Guid reviewedByUserId, string? note)
    {
        ReviewStatus = ProofDocumentReviewStatus.ResubmissionRequired;
        ReviewedByUserId = reviewedByUserId;
        ReviewedAt = DateTime.UtcNow;
        RejectionNote = note;
    }

    public static TaxProofDocument Upload(
        Guid tenantId, Guid employeeId, int financialYearStartYear,
        string category, string fileName, string contentType, byte[] content, Guid uploadedByUserId,
        int? month = null, int? year = null, string? referenceNumber = null)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            FinancialYearStartYear = financialYearStartYear,
            Category = category,
            FileName = fileName,
            ContentType = contentType,
            SizeBytes = content.LongLength,
            FileContent = content,
            UploadedAt = DateTime.UtcNow,
            UploadedBy = uploadedByUserId,
            Month = month,
            Year = year,
            ReferenceNumber = referenceNumber,
        };
}
