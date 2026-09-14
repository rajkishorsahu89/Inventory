using ERP.Modules.Payroll.Application.Reimbursements;
using ERP.Modules.Payroll.Application.Reimbursements.ApproveClaim;
using ERP.Modules.Payroll.Application.Reimbursements.GetClaims;
using ERP.Modules.Payroll.Application.Reimbursements.GetClaimsForEmployee;
using ERP.Modules.Payroll.Application.Reimbursements.GetPendingClaims;
using ERP.Modules.Payroll.Application.Reimbursements.RejectClaim;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

[ApiController]
[Route("api/payroll/reimbursement-claims")]
[Authorize]
[RequireModule("PAYROLL")]
public class ReimbursementClaimsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReimbursementClaimsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Reimbursement.View")]
    public async Task<ActionResult<IReadOnlyList<ReimbursementClaimDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetClaimsQuery(), cancellationToken));

    [HttpGet("pending")]
    [RequirePermission("Reimbursement.View")]
    public async Task<ActionResult<IReadOnlyList<ReimbursementClaimDto>>> GetPending(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPendingClaimsQuery(), cancellationToken));

    [HttpGet("employee/{employeeId:guid}")]
    [RequirePermission("Reimbursement.View")]
    public async Task<ActionResult<IReadOnlyList<ReimbursementClaimDto>>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetClaimsForEmployeeQuery(employeeId), cancellationToken));

    [HttpPost("{id:guid}/approve")]
    [RequirePermission("Reimbursement.Approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ApproveClaimCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("Reimbursement.Approve")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectClaimCommand(id), cancellationToken);
        return NoContent();
    }
}
