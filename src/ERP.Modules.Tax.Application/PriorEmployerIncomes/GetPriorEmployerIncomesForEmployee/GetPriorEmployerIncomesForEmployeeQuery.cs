using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.GetPriorEmployerIncomesForEmployee;

public record GetPriorEmployerIncomesForEmployeeQuery(Guid EmployeeId, int FinancialYearStartYear) : IRequest<IReadOnlyList<PriorEmployerIncomeDto>>;
