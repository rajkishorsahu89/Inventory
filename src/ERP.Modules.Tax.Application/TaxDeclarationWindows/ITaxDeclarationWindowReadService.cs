namespace ERP.Modules.Tax.Application.TaxDeclarationWindows;

public interface ITaxDeclarationWindowReadService
{
    Task<TaxDeclarationWindowDto?> GetActiveForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken);
    Task<IReadOnlyList<TaxDeclarationWindowDto>> GetAll(CancellationToken cancellationToken);
}
