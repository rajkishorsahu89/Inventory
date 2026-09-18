using ERP.Api.Documents;
using ERP.Modules.Payroll.Application.PayrollRuns.ApprovePayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.DiscardPayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRuns;
using ERP.Modules.Payroll.Application.PayrollRuns.ReversePayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

[ApiController]
[Route("api/payroll/runs")]
[Authorize]
[RequireModule("PAYROLL")]
public class PayrollRunsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly PayslipEmailSender _payslipEmailSender;

    public PayrollRunsController(IMediator mediator, PayslipEmailSender payslipEmailSender)
    {
        _mediator = mediator;
        _payslipEmailSender = payslipEmailSender;
    }

    [HttpPost]
    [RequirePermission("Payroll.Run")]
    public async Task<ActionResult<Guid>> Run(RunPayrollCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Payroll.View")]
    public async Task<ActionResult<PayrollRunDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var run = await _mediator.Send(new GetPayrollRunQuery(id), cancellationToken);
        return run is null ? NotFound() : Ok(run);
    }

    [HttpGet]
    [RequirePermission("Payroll.View")]
    public async Task<ActionResult<IReadOnlyList<PayrollRunSummaryDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPayrollRunsQuery(), cancellationToken));

    [HttpPost("{id:guid}/approve")]
    [RequirePermission("Payroll.Approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ApprovePayrollRunCommand(id), cancellationToken);
        await _payslipEmailSender.SendForRun(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reverse")]
    [RequirePermission("Payroll.Approve")]
    public async Task<IActionResult> Reverse(Guid id, ReversePayrollRunRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReversePayrollRunCommand(id, body.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/discard")]
    [RequirePermission("Payroll.Approve")]
    public async Task<IActionResult> Discard(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DiscardPayrollRunCommand(id), cancellationToken);
        return NoContent();
    }
}

public record ReversePayrollRunRequest(string? Reason);
