namespace ERP.Modules.Tax.Application.TaxDeclarations;

public interface IEmployeeTaxDeclarationReadService
{
    Task<EmployeeTaxDeclarationDto?> GetForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeTaxDeclarationDto>> GetPending(CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeTaxDeclarationDto>> GetAll(CancellationToken cancellationToken);
}
