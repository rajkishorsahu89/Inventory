namespace ERP.Modules.Tax.Application.TaxDeclarationWindows;

public record TaxDeclarationWindowDto(
    Guid Id,
    int FinancialYearStartYear,
    DateTime OpenedAt,
    Guid OpenedBy,
    DateTime StartsAt,
    DateTime EndsAt,
    DateTime? ClosedAt,
    Guid? ClosedBy,
    bool IsOpen);
