namespace ERP.Modules.Tax.Application.TaxProofDocuments;

public record EmployeeProofSubmissionDto(
    Guid Id,
    Guid EmployeeId,
    int FinancialYearStartYear,
    string Status,
    DateTime? SubmittedAt,
    DateTime UpdatedAt,
    DateTime? ReviewedAt,
    string? ReviewNotes);
