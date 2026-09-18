using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.GetPlans;

public record GetPlansQuery : IRequest<IReadOnlyList<PlanDto>>;
