using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.GetPendingPriorEmployerIncomes;

public record GetPendingPriorEmployerIncomesQuery : IRequest<IReadOnlyList<PriorEmployerIncomeDto>>;
