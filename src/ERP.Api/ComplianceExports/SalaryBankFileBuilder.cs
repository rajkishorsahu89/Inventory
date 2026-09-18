using System.Text;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
using MediatR;

namespace ERP.Api.ComplianceExports;

// A generic CSV salary-transfer batch for one Completed payroll run — every bank's
// actual NEFT/RTGS bulk-upload format differs (a real integration would need the
// specific bank's column layout), so this is the common denominator a finance team
// can reshape into whichever format their bank needs, not a bank-specific file.
// Scoped to one run, not a wage-period aggregate across runs, matching how
// PayslipEmailSender already sends payslips per run rather than per period.
public class SalaryBankFileBuilder
{
    private readonly IMediator _mediator;

    public SalaryBankFileBuilder(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<byte[]?> Build(Guid payrollRunId, CancellationToken cancellationToken)
    {
        var run = await _mediator.Send(new GetPayrollRunQuery(payrollRunId), cancellationToken);
        if (run is null || run.Status != "Completed")
            return null;

        var employees = await _mediator.Send(new GetEmployeesQuery(), cancellationToken);
        var employeeById = employees.ToDictionary(e => e.Id);

        var sb = new StringBuilder();
        sb.AppendLine("Employee Name,Account Number,IFSC Code,Account Holder Name,Amount,Narration");

        foreach (var item in run.Items.OrderBy(i => i.NetPay))
        {
            employeeById.TryGetValue(item.EmployeeId, out var employee);
            var employeeName = employee is null ? "Unknown employee" : $"{employee.FirstName} {employee.LastName}";
            var accountHolderName = employee?.BankAccountHolderName ?? employeeName;
            var narration = $"Salary {run.PayPeriodMonth:D2}-{run.PayPeriodYear}";

            sb.AppendLine(
                $"{Escape(employeeName)},{Escape(employee?.BankAccountNumber)},{Escape(employee?.BankIfscCode)}," +
                $"{Escape(accountHolderName)},{item.NetPay:F2},{Escape(narration)}");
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
