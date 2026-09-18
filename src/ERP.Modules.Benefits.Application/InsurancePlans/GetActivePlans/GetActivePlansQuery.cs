using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.GetActivePlans;

public record GetActivePlansQuery : IRequest<IReadOnlyList<PlanDto>>;
