namespace ERP.Modules.Tax.Application.TaxProofDocuments;

public record TaxProofDocumentDto(
    Guid Id,
    Guid EmployeeId,
    int FinancialYearStartYear,
    string Category,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTime UploadedAt,
    int? Month,
    int? Year,
    string? ReferenceNumber,
    string ReviewStatus,
    DateTime? ReviewedAt,
    string? RejectionNote);
