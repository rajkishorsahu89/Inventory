namespace ERP.Modules.Tax.Domain.TaxDeclarationWindows;

public interface ITaxDeclarationWindowRepository
{
    Task<TaxDeclarationWindow?> GetById(Guid id, CancellationToken cancellationToken);
    Task<TaxDeclarationWindow?> GetActiveForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken);
    Task Add(TaxDeclarationWindow window, CancellationToken cancellationToken);
}
