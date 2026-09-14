namespace ERP.Modules.Payroll.Domain.PayrollRuns;

// One Completed PayrollItem's full figures for one pay period, with enough period
// info (month/year) for the caller to derive quarters itself — unlike
// PayrollItemFinancialYearTotals (a pre-summed annual total across 4 fields), Form
// 16 needs quarter-wise TDS and the full annual salary breakup, neither of which a
// single aggregate can produce.
public record PayrollItemPeriodDto(
    int PayPeriodMonth,
    int PayPeriodYear,
    decimal Basic,
    decimal Hra,
    decimal SpecialAllowance,
    decimal GrossPay,
    decimal BonusAmount,
    decimal PfEmployeeContribution,
    decimal EsiEmployeeDeduction,
    decimal TaxDeducted);
