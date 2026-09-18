using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.DeactivatePlan;

public record DeactivatePlanCommand(Guid PlanId) : IRequest;
