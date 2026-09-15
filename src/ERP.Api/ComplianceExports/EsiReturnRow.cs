namespace ERP.Api.ComplianceExports;

public record EsiReturnRow(
    string IpNumber,
    string EmployeeName,
    string WagePeriod,
    decimal TotalWagesPaid,
    decimal EmployeeContribution,
    decimal EmployerContribution);
