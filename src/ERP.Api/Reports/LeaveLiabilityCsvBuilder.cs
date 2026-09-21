using System.Text;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.HR.Application.Leave.GetLeaveBalance;
using MediatR;

namespace ERP.Api.Reports;

// Outstanding leave balance (in days) per active employee per leave type, for a
// given calendar year — what finance/HR needs to see the org's accrued leave
// liability. GetLeaveBalanceQuery is per-employee (it's what My Workspace calls for
// one person), so this just fans it out across every active employee and flattens
// the result into one CSV.
public class LeaveLiabilityCsvBuilder
{
    private readonly IMediator _mediator;

    public LeaveLiabilityCsvBuilder(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<byte[]> Build(int year, CancellationToken cancellationToken)
    {
        var employees = await _mediator.Send(new GetEmployeesQuery(), cancellationToken);
        var activeEmployees = employees.Where(e => e.Status == "Active").OrderBy(e => $"{e.FirstName} {e.LastName}").ToList();

        var sb = new StringBuilder();
        sb.AppendLine("Employee Name,Employee Email,Leave Type,Entitlement,Used,Remaining");

        foreach (var employee in activeEmployees)
        {
            var balances = await _mediator.Send(new GetLeaveBalanceQuery(employee.Id, year), cancellationToken);
            var employeeName = $"{employee.FirstName} {employee.LastName}";

            foreach (var balance in balances)
            {
                sb.AppendLine(string.Join(",",
                    Escape(employeeName), Escape(employee.Email), Escape(balance.LeaveType),
                    balance.Entitlement, balance.Used, balance.Remaining));
            }
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string Escape(string? value)
    {
        var text = value ?? "";
        return text.Contains(',') || text.Contains('"')
            ? $"\"{text.Replace("\"", "\"\"")}\""
            : text;
    }
}
