namespace ERP.Modules.Payroll.Application.Reimbursements;

public record ReimbursementReceiptDto(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset UploadedAt);
