using ERP.Modules.Payroll.Application.Reimbursements;
using ERP.Modules.Payroll.Application.Reimbursements.ApproveClaim;
using ERP.Modules.Payroll.Application.Reimbursements.DownloadReceipt;
using ERP.Modules.Payroll.Application.Reimbursements.GetClaims;
using ERP.Modules.Payroll.Application.Reimbursements.GetClaimsForEmployee;
using ERP.Modules.Payroll.Application.Reimbursements.GetPendingClaims;
using ERP.Modules.Payroll.Application.Reimbursements.GetReceiptsForClaim;
using ERP.Modules.Payroll.Application.Reimbursements.GetReimbursementPolicies;
using ERP.Modules.Payroll.Application.Reimbursements.RejectClaim;
using ERP.Modules.Payroll.Application.Reimbursements.SetReimbursementPolicy;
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

    // Read-only: an approver needs to see evidence before deciding a claim, but
    // uploading/removing receipts is ESS-only (see EssController) — a claim's
    // owner manages their own evidence, an approver only reviews it.
    [HttpGet("{id:guid}/receipts")]
    [RequirePermission("Reimbursement.View")]
    public async Task<ActionResult<IReadOnlyList<ReimbursementReceiptDto>>> GetReceipts(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetReceiptsForClaimQuery(id), cancellationToken));

    [HttpGet("{id:guid}/receipts/{receiptId:guid}/download")]
    [RequirePermission("Reimbursement.View")]
    public async Task<IActionResult> DownloadReceipt(Guid id, Guid receiptId, CancellationToken cancellationToken)
    {
        var download = await _mediator.Send(new DownloadReimbursementReceiptQuery(id, receiptId), cancellationToken);
        return download is null ? NotFound() : File(download.Content, download.ContentType, download.FileName);
    }

    // Whoever can approve claims can set the policy that decides which claims
    // never need approving in the first place — same audience, no new permission.
    [HttpGet("policies")]
    [RequirePermission("Reimbursement.View")]
    public async Task<ActionResult<IReadOnlyList<ReimbursementPolicyDto>>> GetPolicies(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetReimbursementPoliciesQuery(), cancellationToken));

    [HttpPut("policies/{category}")]
    [RequirePermission("Reimbursement.Approve")]
    public async Task<IActionResult> SetPolicy(string category, SetReimbursementPolicyRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SetReimbursementPolicyCommand(category, body.AutoApproveLimit, body.ReceiptRequiredAbove), cancellationToken);
        return NoContent();
    }
}

public record SetReimbursementPolicyRequest(decimal AutoApproveLimit, decimal ReceiptRequiredAbove);
