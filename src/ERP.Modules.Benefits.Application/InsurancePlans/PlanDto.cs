namespace ERP.Modules.Benefits.Application.InsurancePlans;

public record PlanDto(Guid Id, string Name, string Provider, string Type, decimal CoverageAmount, decimal MonthlyPremium, bool IsActive);
