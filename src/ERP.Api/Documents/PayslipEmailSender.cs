using ERP.Modules.HR.Application.Employees.GetEmployee;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
using ERP.Platform.Email;
using MediatR;

namespace ERP.Api.Documents;

// Fires after a payroll run is approved. Reuses PayslipPdfBuilder so the emailed
// PDF is byte-identical to the one ESS/admin can already download — this is not a
// second PDF-generation path. One employee's email failing (missing address, bad
// PDF, transient send error) must not stop the rest of the run's employees from
// receiving theirs, so each send is isolated and logged rather than letting one
// failure abort the loop.
public class PayslipEmailSender
{
    private readonly IMediator _mediator;
    private readonly PayslipPdfBuilder _payslipPdfBuilder;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<PayslipEmailSender> _logger;

    public PayslipEmailSender(IMediator mediator, PayslipPdfBuilder payslipPdfBuilder, IEmailSender emailSender, ILogger<PayslipEmailSender> logger)
    {
        _mediator = mediator;
        _payslipPdfBuilder = payslipPdfBuilder;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task SendForRun(Guid payrollRunId, CancellationToken cancellationToken)
    {
        var run = await _mediator.Send(new GetPayrollRunQuery(payrollRunId), cancellationToken);
        if (run is null)
            return;

        var periodLabel = new DateOnly(run.PayPeriodYear, run.PayPeriodMonth, 1).ToString("MMMM yyyy");

        foreach (var item in run.Items)
        {
            try
            {
                await SendForEmployee(item.EmployeeId, run.Id, periodLabel, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to email payslip to employee {EmployeeId} for payroll run {PayrollRunId}.", item.EmployeeId, payrollRunId);
            }
        }
    }

    private async Task SendForEmployee(Guid employeeId, Guid payrollRunId, string periodLabel, CancellationToken cancellationToken)
    {
        var employee = await _mediator.Send(new GetEmployeeQuery(employeeId), cancellationToken);
        if (employee is null || string.IsNullOrWhiteSpace(employee.Email))
            return;

        var pdf = await _payslipPdfBuilder.Build(employeeId, payrollRunId, cancellationToken);
        if (pdf is null)
            return;

        var subject = $"Your payslip for {periodLabel} is ready";
        var body = $"<p>Hi {employee.FirstName},</p><p>Your payslip for <strong>{periodLabel}</strong> is attached as a PDF.</p>";

        await _emailSender.SendAsync(
            employee.Email,
            subject,
            body,
            cancellationToken,
            new[] { new EmailAttachment($"Payslip-{periodLabel}.pdf", "application/pdf", pdf) },
            context: "payroll.payslip_emailed");
    }
}
