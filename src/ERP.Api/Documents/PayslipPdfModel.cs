namespace ERP.Api.Documents;

public record PayslipPdfModel(
    string OrganisationName,
    string EmployeeName,
    string? DesignationName,
    string EmployeeEmail,
    int PayPeriodMonth,
    int PayPeriodYear,
    string RunStatus,
    string RunType,
    DateTime RunDate,
    decimal Basic,
    decimal Hra,
    decimal SpecialAllowance,
    decimal GrossPay,
    decimal PfEmployeeContribution,
    decimal PfEmployerContribution,
    decimal PensionContribution,
    decimal EsiEmployeeDeduction,
    decimal EsiEmployerContribution,
    decimal TaxDeducted,
    decimal ProfessionalTaxDeducted,
    decimal LoanDeduction,
    decimal ReimbursementAmount,
    decimal BonusAmount,
    decimal GratuityAmount,
    decimal LeaveEncashmentAmount,
    int LopDays,
    decimal LopDeduction,
    decimal NetPay)
{
    public string MonthName => new DateTime(PayPeriodYear, PayPeriodMonth, 1).ToString("MMMM");
}
