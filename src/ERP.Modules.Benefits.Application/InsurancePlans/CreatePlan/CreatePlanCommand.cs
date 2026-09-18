using ERP.Modules.Benefits.Domain.InsurancePlans;
using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.CreatePlan;

public record CreatePlanCommand(string Name, string Provider, InsurancePlanType Type, decimal CoverageAmount, decimal MonthlyPremium) : IRequest<Guid>;
