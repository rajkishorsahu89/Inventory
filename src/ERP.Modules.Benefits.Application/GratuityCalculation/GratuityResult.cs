namespace ERP.Modules.Benefits.Application.GratuityCalculation;

public record GratuityResult(int CompletedYears, bool Eligible, decimal Amount);
