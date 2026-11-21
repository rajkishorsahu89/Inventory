using ERP.Api.Documents;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Application.PayrollRuns.ApprovePayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.DiscardPayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRuns;
using ERP.Modules.Payroll.Application.PayrollRuns.LockPayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.ReversePayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;
using ERP.Modules.Payroll.Application.PayrollRuns.SimulatePayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.UnlockPayrollRun;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using ERP.Platform.Audit;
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
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITenantActivityLogger _activityLogger;

    public PayrollRunsController(
        IMediator mediator,
        PayslipEmailSender payslipEmailSender,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        ITenantActivityLogger activityLogger)
    {
        _mediator = mediator;
        _payslipEmailSender = payslipEmailSender;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _activityLogger = activityLogger;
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
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "payroll_run.approved", $"Approved payroll run {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reverse")]
    [RequirePermission("Payroll.Approve")]
    public async Task<IActionResult> Reverse(Guid id, ReversePayrollRunRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReversePayrollRunCommand(id, body.Reason), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "payroll_run.reversed",
            $"Reversed payroll run {id}.{(string.IsNullOrWhiteSpace(body.Reason) ? "" : $" Reason: {body.Reason}")}", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/discard")]
    [RequirePermission("Payroll.Approve")]
    public async Task<IActionResult> Discard(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DiscardPayrollRunCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "payroll_run.discarded", $"Discarded payroll run {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPost("simulate")]
    [RequirePermission("Payroll.View")]
    public async Task<ActionResult<IReadOnlyList<PayrollSimulationItemDto>>> Simulate(
        SimulatePayrollRunRequest body, CancellationToken cancellationToken)
    {
        var query = new SimulatePayrollRunQuery(
            body.PayPeriodMonth, body.PayPeriodYear,
            body.RunType ?? PayrollRunType.Regular,
            body.EmployeeIds);
        return Ok(await _mediator.Send(query, cancellationToken));
    }

    [HttpPost("{id:guid}/lock")]
    [RequirePermission("Payroll.Approve")]
    public async Task<IActionResult> Lock(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new LockPayrollRunCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "payroll_run.locked", $"Locked payroll run {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/unlock")]
    [RequirePermission("Payroll.Approve")]
    public async Task<IActionResult> Unlock(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UnlockPayrollRunCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "payroll_run.unlocked", $"Unlocked payroll run {id}.", cancellationToken);
        return NoContent();
    }
}

public record ReversePayrollRunRequest(string? Reason);
public record SimulatePayrollRunRequest(int PayPeriodMonth, int PayPeriodYear, PayrollRunType? RunType, IReadOnlyList<Guid>? EmployeeIds);
