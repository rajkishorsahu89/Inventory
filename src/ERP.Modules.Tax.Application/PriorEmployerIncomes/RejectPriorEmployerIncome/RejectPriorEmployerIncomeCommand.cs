using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.RejectPriorEmployerIncome;

public record RejectPriorEmployerIncomeCommand(Guid Id, string? Reason) : IRequest;
