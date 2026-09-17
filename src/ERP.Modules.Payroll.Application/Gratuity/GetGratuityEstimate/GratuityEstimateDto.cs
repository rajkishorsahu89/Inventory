namespace ERP.Modules.Payroll.Application.Gratuity.GetGratuityEstimate;

public record GratuityEstimateDto(
    Guid EmployeeId,
    DateOnly DateOfJoining,
    DateOnly AsOfDate,
    decimal LastDrawnBasic,
    int CompletedYears,
    bool Eligible,
    decimal Amount);
