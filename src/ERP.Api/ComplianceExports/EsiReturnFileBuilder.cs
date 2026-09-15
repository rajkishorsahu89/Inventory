using System.Text;
using ERP.Modules.Benefits.Application.EsiProfiles.GetAllEsiProfiles;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForContributionPeriod;
using MediatR;

namespace ERP.Api.ComplianceExports;

// Correct informational structure for ESIC's half-yearly return — a pipe-delimited
// flat file, structurally correct but not ESIC-portal-validated. One row per
// employee who had a non-zero ESI contribution summed across the whole half
// (an employee who stayed above the ₹21,000 wage ceiling the entire period — so
// nothing was ever withheld — is correctly excluded, enforcing the "no export for
// money never withheld" rule at the final step too). A CA/compliance review is
// required before actual filing.
public class EsiReturnFileBuilder
{
    private static readonly string[] MonthNames =
    [
        "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"
    ];

    private readonly IMediator _mediator;

    public EsiReturnFileBuilder(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<byte[]?> Build(int financialYearStartYear, int half, CancellationToken cancellationToken)
    {
        var items = await _mediator.Send(new GetPayrollItemsForContributionPeriodQuery(financialYearStartYear, half), cancellationToken);
        if (items.Count == 0)
            return null;

        var profiles = await _mediator.Send(new GetAllEsiProfilesQuery(), cancellationToken);
        var profileByEmployeeId = profiles.ToDictionary(p => p.EmployeeId);

        var employees = await _mediator.Send(new GetEmployeesQuery(), cancellationToken);
        var employeeById = employees.ToDictionary(e => e.Id);

        var wagePeriod = WagePeriodDisplay(financialYearStartYear, half);

        var rows = items
            .GroupBy(i => i.EmployeeId)
            .Select(g => new
            {
                EmployeeId = g.Key,
                TotalWagesPaid = g.Sum(i => i.GrossPay),
                EmployeeContribution = g.Sum(i => i.EsiEmployeeDeduction),
                EmployerContribution = g.Sum(i => i.EsiEmployerContribution)
            })
            // Only employees with something actually withheld across the half —
            // an always-above-ceiling employee has nothing to report.
            .Where(g => g.EmployeeContribution > 0)
            .Select(g =>
            {
                profileByEmployeeId.TryGetValue(g.EmployeeId, out var profile);
                employeeById.TryGetValue(g.EmployeeId, out var employee);

                return new EsiReturnRow(
                    IpNumber: profile?.EsiNumber ?? "Not Available",
                    EmployeeName: employee is null ? "Unknown employee" : $"{employee.FirstName} {employee.LastName}",
                    WagePeriod: wagePeriod,
                    TotalWagesPaid: g.TotalWagesPaid,
                    EmployeeContribution: g.EmployeeContribution,
                    EmployerContribution: g.EmployerContribution);
            })
            .OrderBy(r => r.EmployeeName)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine("IP NUMBER|EMPLOYEE NAME|WAGE PERIOD|TOTAL WAGES PAID|EMPLOYEE CONTRIBUTION|EMPLOYER CONTRIBUTION|NO OF DAYS|");
        foreach (var row in rows)
        {
            sb.AppendLine(
                $"{row.IpNumber}|{row.EmployeeName}|{row.WagePeriod}|{row.TotalWagesPaid:F2}|" +
                $"{row.EmployeeContribution:F2}|{row.EmployerContribution:F2}|0|");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string WagePeriodDisplay(int financialYearStartYear, int half) => half switch
    {
        1 => $"{MonthNames[3]} {financialYearStartYear} to {MonthNames[8]} {financialYearStartYear}",
        2 => $"{MonthNames[9]} {financialYearStartYear} to {MonthNames[2]} {financialYearStartYear + 1}",
        _ => throw new ArgumentOutOfRangeException(nameof(half), "Half must be 1 or 2.")
    };
}
