using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Contracts.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using ERP.Platform.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/contract-approvals")]
[Authorize]
[RequireModule("CONTRACTS")]
[RequirePermission("Contract.View")]
public class ContractApprovalsController : ControllerBase
{
    private readonly IContractsService _contracts;
    private readonly ITenantContext _tenant;
    private readonly PlatformDbContext _platformDb;
    private readonly INotificationService _notifications;

    public ContractApprovalsController(
        IContractsService contracts,
        ITenantContext tenant,
        PlatformDbContext platformDb,
        INotificationService notifications)
    {
        _contracts = contracts;
        _tenant = tenant;
        _platformDb = platformDb;
        _notifications = notifications;
    }

    [HttpGet("policy")]
    public async Task<IActionResult> GetPolicy(CancellationToken ct)
        => Ok(await _contracts.GetApprovalPolicy(ct));

    [HttpPut("policy")]
    public async Task<IActionResult> SavePolicy([FromBody] SaveApprovalPolicyRequest request, CancellationToken ct)
    {
        await _contracts.SaveApprovalPolicy(_tenant.TenantId, request, ct);
        return NoContent();
    }

    [HttpPost("{contractId:guid}/submit")]
    public async Task<IActionResult> Submit(Guid contractId, CancellationToken ct)
    {
        var contract = await _contracts.GetById(contractId, ct);
        await _contracts.SubmitForApproval(contractId, ct);

        // Notify each configured approver if they have an account
        var policy = await _contracts.GetApprovalPolicy(ct);
        if (policy.IsEnabled && policy.Steps.Count > 0)
        {
            var emails = policy.Steps.Select(s => s.ApproverEmail.Trim().ToLowerInvariant()).ToList();
            var users = await _platformDb.Users.AsNoTracking()
                .Where(u => u.OrganisationId == _tenant.TenantId && emails.Contains(u.Email))
                .ToListAsync(ct);

            var title = contract?.Title ?? contractId.ToString();
            foreach (var user in users)
                await _notifications.Create(
                    _tenant.TenantId, user.Id,
                    "Contract awaiting your approval",
                    $"Contract \"{title}\" has been submitted and requires your approval.",
                    "/contracts/approvals",
                    NotificationCategory.ContractApprovalRequested, ct);
        }

        return NoContent();
    }

    [HttpGet("pending")]
    public async Task<IActionResult> GetPending(CancellationToken ct)
        => Ok(await _contracts.GetPendingApprovals(ct));

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(CancellationToken ct)
        => Ok(await _contracts.GetApprovalHistory(ct));

    [HttpPost("{contractId:guid}/approve")]
    public async Task<IActionResult> Approve(Guid contractId, [FromBody] DecideApprovalRequest request, CancellationToken ct)
    {
        await _contracts.ApproveContract(contractId, request, ct);
        return NoContent();
    }

    [HttpPost("{contractId:guid}/reject")]
    public async Task<IActionResult> Reject(Guid contractId, [FromBody] DecideApprovalRequest request, CancellationToken ct)
    {
        await _contracts.RejectContract(contractId, request, ct);
        return NoContent();
    }
}
