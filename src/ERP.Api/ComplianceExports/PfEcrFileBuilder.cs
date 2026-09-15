using System.Text;
using ERP.Modules.Benefits.Application.PfProfiles.GetAllPfProfiles;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForPeriod;
using MediatR;

namespace ERP.Api.ComplianceExports;

// Correct informational structure for the EPFO's monthly Electronic Challan-cum-
// Return (ECR) — a pipe-delimited flat file matching EPFO's published field order,
// structurally correct but not EPFO-portal-validated. One row per employee who
// actually had a PF contribution withheld that wage month (a zero-contribution
// employee, e.g. opted out mid-month, is correctly omitted — there's nothing to
// remit for them). A CA/compliance review is required before actual filing.
public class PfEcrFileBuilder
{
    private readonly IMediator _mediator;

    public PfEcrFileBuilder(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<byte[]?> Build(int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken)
    {
        var items = await _mediator.Send(new GetPayrollItemsForPeriodQuery(payPeriodMonth, payPeriodYear), cancellationToken);
        if (items.Count == 0)
            return null;

        var profiles = await _mediator.Send(new GetAllPfProfilesQuery(), cancellationToken);
        var profileByEmployeeId = profiles.ToDictionary(p => p.EmployeeId);

        var employees = await _mediator.Send(new GetEmployeesQuery(), cancellationToken);
        var employeeById = employees.ToDictionary(e => e.Id);

        var rows = items
            .GroupBy(i => i.EmployeeId)
            .Select(g => new
            {
                EmployeeId = g.Key,
                GrossWages = g.Sum(i => i.GrossPay),
                EpfWages = g.Sum(i => i.PfWage),
                // EPS wages only accrue for the runs where pension was actually
                // applicable that month — a mixed history (pension toggled
                // mid-month) is a real, if rare, possibility.
                EpsWages = g.Sum(i => i.PensionContribution > 0 ? i.PfWage : 0),
                EdliWages = g.Sum(i => i.PfWage),
                EpfContriRemitted = g.Sum(i => i.PfEmployeeContribution),
                EpsContriRemitted = g.Sum(i => i.PensionContribution),
                EpfEpsDiffRemitted = g.Sum(i => i.PfEmployerContribution)
            })
            // Only employees who actually had something withheld that month —
            // nothing to remit for anyone else, regardless of PF-profile status.
            .Where(g => g.EpfContriRemitted > 0)
            .Select(g =>
            {
                profileByEmployeeId.TryGetValue(g.EmployeeId, out var profile);
                employeeById.TryGetValue(g.EmployeeId, out var employee);

                return new PfEcrRow(
                    Uan: profile?.Uan ?? "Not Available",
                    MemberName: employee is null ? "Unknown employee" : $"{employee.FirstName} {employee.LastName}",
                    GrossWages: g.GrossWages,
                    EpfWages: g.EpfWages,
                    EpsWages: g.EpsWages,
                    EdliWages: g.EdliWages,
                    EpfContriRemitted: g.EpfContriRemitted,
                    EpsContriRemitted: g.EpsContriRemitted,
                    EpfEpsDiffRemitted: g.EpfEpsDiffRemitted);
            })
            .OrderBy(r => r.MemberName)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine("UAN|MEMBER NAME|GROSS WAGES|EPF WAGES|EPS WAGES|EDLI WAGES|EPF CONTRI REMITTED|EPS CONTRI REMITTED|EPF EPS DIFF REMITTED|NCP DAYS|REFUND OF ADVANCES|");
        foreach (var row in rows)
        {
            sb.AppendLine(
                $"{row.Uan}|{row.MemberName}|{row.GrossWages:F2}|{row.EpfWages:F2}|{row.EpsWages:F2}|{row.EdliWages:F2}|" +
                $"{row.EpfContriRemitted:F2}|{row.EpsContriRemitted:F2}|{row.EpfEpsDiffRemitted:F2}|0|0.00|");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}
