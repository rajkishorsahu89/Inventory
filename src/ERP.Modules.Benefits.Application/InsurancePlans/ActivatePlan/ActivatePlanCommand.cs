using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.ActivatePlan;

public record ActivatePlanCommand(Guid PlanId) : IRequest;
