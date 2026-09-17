using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.AddPriorEmployerIncomeForEmployee;

public record AddPriorEmployerIncomeForEmployeeCommand(
    Guid EmployeeId, int FinancialYearStartYear, string EmployerName, decimal IncomeEarned, decimal TaxDeducted) : IRequest<Guid>;
