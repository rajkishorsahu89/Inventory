namespace ERP.Modules.Tax.Domain.PriorEmployerIncomes;

public interface IPriorEmployerIncomeRepository
{
    Task<PriorEmployerIncome?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PriorEmployerIncome>> GetForEmployeeAndFinancialYear(
        Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);

    // Used by TaxCalculationService — only Verified entries ever affect tax.
    Task<IReadOnlyList<PriorEmployerIncome>> GetVerifiedForEmployeeAndFinancialYear(
        Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);

    Task Add(PriorEmployerIncome entry, CancellationToken cancellationToken);
}
