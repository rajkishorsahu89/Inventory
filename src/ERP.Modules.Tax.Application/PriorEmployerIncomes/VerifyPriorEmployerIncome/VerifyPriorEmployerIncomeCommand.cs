using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.VerifyPriorEmployerIncome;

public record VerifyPriorEmployerIncomeCommand(Guid Id) : IRequest;
