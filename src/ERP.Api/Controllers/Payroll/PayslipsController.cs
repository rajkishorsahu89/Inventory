using ERP.Api.Documents;
using ERP.Modules.Payroll.Application.Payslips;
using ERP.Modules.Payroll.Application.Payslips.GetMyPayslips;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

// Admin-facing payslip access — any employee, gated by Payroll.View, as opposed to
// EssController's payslip endpoints which are always scoped to the caller's own
// employee record. GetMyPayslipsQuery is reused here even though its name says
// "My": it's shaped as (EmployeeId), so it's just as valid for looking up someone
// else's payslips when the caller is an admin.
[ApiController]
[Route("api/payroll/payslips")]
[Authorize]
[RequireModule("PAYROLL")]
public class PayslipsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly PayslipPdfBuilder _payslipPdfBuilder;

    public PayslipsController(IMediator mediator, PayslipPdfBuilder payslipPdfBuilder)
    {
        _mediator = mediator;
        _payslipPdfBuilder = payslipPdfBuilder;
    }

    [HttpGet("employee/{employeeId:guid}")]
    [RequirePermission("Payroll.View")]
    public async Task<ActionResult<IReadOnlyList<PayslipSummaryDto>>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyPayslipsQuery(employeeId), cancellationToken));

    [HttpGet("employee/{employeeId:guid}/runs/{payrollRunId:guid}/pdf")]
    [RequirePermission("Payroll.View")]
    public async Task<IActionResult> GetPdf(Guid employeeId, Guid payrollRunId, CancellationToken cancellationToken)
    {
        var pdf = await _payslipPdfBuilder.Build(employeeId, payrollRunId, cancellationToken);
        return pdf is null ? NotFound() : File(pdf, "application/pdf", $"Payslip-{payrollRunId}.pdf");
    }
}
