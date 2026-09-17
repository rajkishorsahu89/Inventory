namespace ERP.Modules.Tax.Application.PriorEmployerIncomes;

public interface IPriorEmployerIncomeReadService
{
    Task<IReadOnlyList<PriorEmployerIncomeDto>> GetForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);
    Task<IReadOnlyList<PriorEmployerIncomeDto>> GetPending(CancellationToken cancellationToken);
}
