using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.AmendPriorEmployerIncome;

public record AmendPriorEmployerIncomeCommand(Guid Id, Guid EmployeeId, string EmployerName, decimal IncomeEarned, decimal TaxDeducted) : IRequest;
