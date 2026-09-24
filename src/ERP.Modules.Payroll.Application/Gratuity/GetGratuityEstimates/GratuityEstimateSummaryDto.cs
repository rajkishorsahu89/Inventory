namespace ERP.Modules.Payroll.Application.Gratuity.GetGratuityEstimates;

public record GratuityEstimateSummaryDto(
    Guid EmployeeId,
    string EmployeeName,
    DateOnly DateOfJoining,
    decimal LastDrawnBasic,
    int CompletedYears,
    bool Eligible,
    decimal Amount);
