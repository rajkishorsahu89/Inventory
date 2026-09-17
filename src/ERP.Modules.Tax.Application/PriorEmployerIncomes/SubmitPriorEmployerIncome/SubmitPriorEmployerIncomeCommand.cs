using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.SubmitPriorEmployerIncome;

public record SubmitPriorEmployerIncomeCommand(
    Guid EmployeeId, int FinancialYearStartYear, string EmployerName, decimal IncomeEarned, decimal TaxDeducted) : IRequest<Guid>;
