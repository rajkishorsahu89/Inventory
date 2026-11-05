namespace ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryArrears;

public record SalaryArrearsDto(
    decimal TotalArrears,
    IReadOnlyList<SalaryArrearsMonthDto> Months);

public record SalaryArrearsMonthDto(
    int Month,
    int Year,
    decimal PaidGross,
    decimal CurrentGross,
    decimal Arrears);
