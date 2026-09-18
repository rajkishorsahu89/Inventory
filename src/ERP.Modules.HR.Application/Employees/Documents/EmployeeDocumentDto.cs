namespace ERP.Modules.HR.Application.Employees.Documents;

public record EmployeeDocumentDto(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Category,
    DateTimeOffset UploadedAt,
    bool RequiresSignature,
    DateTimeOffset? SignedAt,
    string? SignatureName);
