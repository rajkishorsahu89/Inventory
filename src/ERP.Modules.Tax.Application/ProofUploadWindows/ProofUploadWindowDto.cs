namespace ERP.Modules.Tax.Application.ProofUploadWindows;

public record ProofUploadWindowDto(
    Guid Id,
    int FinancialYearStartYear,
    DateTime OpenedAt,
    Guid OpenedBy,
    DateTime StartsAt,
    DateTime EndsAt,
    DateTime? ClosedAt,
    Guid? ClosedBy,
    bool IsOpen);
