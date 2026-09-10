using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRuns;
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

    public PayrollRunsController(IMediator mediator)
    {
        _mediator = mediator;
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
}
