using System.Text;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
using MediatR;

namespace ERP.Api.Reports;

// A finance/audit-facing payroll register: every earning and deduction component
// per employee for one run, not just the net-pay bank file SalaryBankFileBuilder
// produces. Same generate-on-demand-and-stream shape — nothing persisted server-side.
public class PayrollRegisterCsvBuilder
{
    private readonly IMediator _mediator;

    public PayrollRegisterCsvBuilder(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<byte[]?> Build(Guid payrollRunId, CancellationToken cancellationToken)
    {
        var run = await _mediator.Send(new GetPayrollRunQuery(payrollRunId), cancellationToken);
        if (run is null)
            return null;

        var employees = await _mediator.Send(new GetEmployeesQuery(), cancellationToken);
        var employeeById = employees.ToDictionary(e => e.Id);

        var sb = new StringBuilder();
        sb.AppendLine(
            "Employee Name,Employee Email,Basic,HRA,Special Allowance,Gross Pay," +
            "PF Employee,PF Employer,Pension,ESI Employee,ESI Employer,Tax Deducted,Professional Tax," +
            "Loan Deduction,Reimbursement,Bonus,Gratuity,Leave Encashment,LOP Days,LOP Deduction,Net Pay");

        foreach (var item in run.Items.OrderBy(i => employeeById.TryGetValue(i.EmployeeId, out var e) ? $"{e.FirstName} {e.LastName}" : ""))
        {
            employeeById.TryGetValue(item.EmployeeId, out var employee);
            var employeeName = employee is null ? "Unknown employee" : $"{employee.FirstName} {employee.LastName}";

            sb.AppendLine(string.Join(",",
                Escape(employeeName), Escape(employee?.Email),
                item.Basic.ToString("F2"), item.Hra.ToString("F2"), item.SpecialAllowance.ToString("F2"), item.GrossPay.ToString("F2"),
                item.PfEmployeeContribution.ToString("F2"), item.PfEmployerContribution.ToString("F2"), item.PensionContribution.ToString("F2"),
                item.EsiEmployeeDeduction.ToString("F2"), item.EsiEmployerContribution.ToString("F2"),
                item.TaxDeducted.ToString("F2"), item.ProfessionalTaxDeducted.ToString("F2"),
                item.LoanDeduction.ToString("F2"), item.ReimbursementAmount.ToString("F2"),
                item.BonusAmount.ToString("F2"), item.GratuityAmount.ToString("F2"), item.LeaveEncashmentAmount.ToString("F2"),
                item.LopDays.ToString(), item.LopDeduction.ToString("F2"),
                item.NetPay.ToString("F2")));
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
