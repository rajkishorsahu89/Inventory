using ERP.Modules.Benefits.Domain.InsurancePlans;
using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.UpdatePlan;

public record UpdatePlanCommand(Guid PlanId, string Name, string Provider, InsurancePlanType Type, decimal CoverageAmount, decimal MonthlyPremium) : IRequest;
