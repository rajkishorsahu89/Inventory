using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Contracts.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using ERP.Platform.Persistence;
using ERP.Platform.Users;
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
    private readonly ICurrentUserContext _currentUser;
    private readonly PlatformDbContext _platformDb;
    private readonly INotificationService _notifications;
    private readonly IUserService _users;

    public ContractApprovalsController(
        IContractsService contracts,
        ITenantContext tenant,
        ICurrentUserContext currentUser,
        PlatformDbContext platformDb,
        INotificationService notifications,
        IUserService users)
    {
        _contracts = contracts;
        _tenant = tenant;
        _currentUser = currentUser;
        _platformDb = platformDb;
        _notifications = notifications;
        _users = users;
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

        var policy = await _contracts.GetApprovalPolicy(ct);
        if (policy.IsEnabled && policy.Steps.Count > 0)
        {
            var emails = policy.Steps.Select(s => s.ApproverEmail.Trim().ToLowerInvariant()).ToList();
            var users = await _platformDb.Users.AsNoTracking()
                .Where(u => u.OrganisationId == _tenant.TenantId && emails.Contains(u.Email))
                .ToListAsync(ct);

            var title = !string.IsNullOrWhiteSpace(contract?.Title)
                ? $"{contract.ContractNumber} – {contract.Title}"
                : contract?.ContractNumber ?? contractId.ToString();
            var actions = new NotificationAction[]
            {
                new("Approve", "primary", Link: $"/contracts/approvals?action=approve&contract={contractId}"),
                new("Reject",  "danger",  Link: $"/contracts/approvals?action=reject&contract={contractId}"),
            };
            foreach (var user in users)
                await _notifications.Create(
                    _tenant.TenantId, user.Id,
                    "Contract awaiting your approval",
                    $"Contract \"{title}\" has been submitted and requires your approval.",
                    "/contracts/approvals",
                    NotificationCategory.ContractApprovalRequested, ct, actions);
        }

        return NoContent();
    }

    [HttpGet("pending")]
    public async Task<IActionResult> GetPending(CancellationToken ct)
        => Ok(await _contracts.GetPendingApprovals(ct));

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(CancellationToken ct)
        => Ok(await _contracts.GetApprovalHistory(ct));

    // Returns { [contractId]: "Approved"|"Rejected"|"Pending" } for the given contract IDs.
    // Used by the shell notification panel to hide stale Approve/Reject buttons.
    [HttpGet("statuses")]
    public async Task<IActionResult> GetStatuses([FromQuery] string ids, CancellationToken ct)
    {
        var contractIds = ids.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Guid.TryParse(s.Trim(), out var g) ? g : (Guid?)null)
            .Where(g => g.HasValue).Select(g => g!.Value).ToList();
        if (contractIds.Count == 0) return Ok(new Dictionary<string, string>());

        var all = await _contracts.GetApprovalHistory(ct);
        var result = contractIds.ToDictionary(
            id => id.ToString(),
            id => all.FirstOrDefault(a => a.ContractId == id)?.ApprovalStatus ?? "Pending");
        return Ok(result);
    }

    [HttpPost("{contractId:guid}/approve")]
    public async Task<IActionResult> Approve(Guid contractId, [FromBody] DecideApprovalRequest? request, CancellationToken ct)
    {
        var decidedByName = request?.DecidedByName;
        if (string.IsNullOrWhiteSpace(decidedByName))
        {
            var allUsers = await _users.GetForOrganisation(_tenant.TenantId, ct);
            var caller = allUsers.FirstOrDefault(u => u.Id == _currentUser.UserId);
            decidedByName = caller is not null ? $"{caller.FirstName} {caller.LastName}" : "Approver";
        }
        await _contracts.ApproveContract(contractId, (request ?? new DecideApprovalRequest(null, decidedByName, null, null, null)) with { DecidedByName = decidedByName }, ct);
        _ = _notifications.ClearActionsByUrlFragment($"contract={contractId}", ct);
        return NoContent();
    }

    [HttpPost("{contractId:guid}/reject")]
    public async Task<IActionResult> Reject(Guid contractId, [FromBody] DecideApprovalRequest? request, CancellationToken ct)
    {
        var decidedByName = request?.DecidedByName;
        if (string.IsNullOrWhiteSpace(decidedByName))
        {
            var allUsers = await _users.GetForOrganisation(_tenant.TenantId, ct);
            var caller = allUsers.FirstOrDefault(u => u.Id == _currentUser.UserId);
            decidedByName = caller is not null ? $"{caller.FirstName} {caller.LastName}" : "Reviewer";
        }
        await _contracts.RejectContract(contractId, (request ?? new DecideApprovalRequest(null, decidedByName, null, null, null)) with { DecidedByName = decidedByName }, ct);
        _ = _notifications.ClearActionsByUrlFragment($"contract={contractId}", ct);
        return NoContent();
    }
}
