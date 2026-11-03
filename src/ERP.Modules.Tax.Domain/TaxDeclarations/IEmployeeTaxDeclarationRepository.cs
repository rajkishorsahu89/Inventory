namespace ERP.Modules.Tax.Domain.TaxDeclarations;

public interface IEmployeeTaxDeclarationRepository
{
    Task<EmployeeTaxDeclaration?> GetById(Guid id, CancellationToken cancellationToken);

    Task<EmployeeTaxDeclaration?> GetForEmployeeAndFinancialYear(
        Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);

    // Used by TaxCalculationService — only a Verified declaration ever affects tax.
    Task<EmployeeTaxDeclaration?> GetVerifiedForEmployeeAndFinancialYear(
        Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);

    Task Add(EmployeeTaxDeclaration declaration, CancellationToken cancellationToken);

    Task<IReadOnlyList<EmployeeTaxDeclaration>> GetAllDraftsForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken);
}
