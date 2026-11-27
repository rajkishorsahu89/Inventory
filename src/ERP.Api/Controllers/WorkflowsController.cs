using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Purchasing.Application;
using ERP.Modules.Sales.Application;
using ERP.Modules.Workflows.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/workflows")]
[Authorize]
[RequireModule("WORKFLOWS")]
[RequirePermission("Workflow.View")]
public class WorkflowsController : ControllerBase
{
    private readonly IWorkflowsService _workflows;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserContext _currentUser;
    private readonly IUserService _users;
    private readonly INotificationService _notifications;
    private readonly ISalesService _sales;
    private readonly IPurchasingService _purchasing;

    public WorkflowsController(
        IWorkflowsService workflows, ITenantContext tenant,
        ICurrentUserContext currentUser, IUserService users,
        INotificationService notifications,
        ISalesService sales, IPurchasingService purchasing)
    {
        _workflows = workflows;
        _tenant = tenant;
        _currentUser = currentUser;
        _users = users;
        _notifications = notifications;
        _sales = sales;
        _purchasing = purchasing;
    }

    [HttpGet("definitions")]
    public async Task<IActionResult> GetDefinitions(CancellationToken ct)
        => Ok(await _workflows.GetDefinitions(ct));

    [HttpGet("definitions/{id:guid}")]
    public async Task<IActionResult> GetDefinition(Guid id, CancellationToken ct)
    {
        var d = await _workflows.GetDefinition(id, ct);
        return d is null ? NotFound() : Ok(d);
    }

    [HttpPost("definitions")]
    public async Task<IActionResult> CreateDefinition([FromBody] CreateWorkflowDefinitionRequest request, CancellationToken ct)
        => Ok(new { id = await _workflows.CreateDefinition(_tenant.TenantId, request, ct) });

    [HttpPut("definitions/{id:guid}")]
    public async Task<IActionResult> UpdateDefinition(Guid id, [FromBody] UpdateWorkflowDefinitionRequest request, CancellationToken ct)
    {
        await _workflows.UpdateDefinition(id, request, ct);
        return NoContent();
    }

    [HttpPost("definitions/{id:guid}/toggle")]
    public async Task<IActionResult> ToggleDefinition(Guid id, CancellationToken ct)
    {
        await _workflows.ToggleDefinition(id, ct);
        return NoContent();
    }

    [HttpDelete("definitions/{id:guid}")]
    public async Task<IActionResult> DeleteDefinition(Guid id, CancellationToken ct)
    {
        await _workflows.DeleteDefinition(id, ct);
        return NoContent();
    }

    [HttpGet("definitions/{id:guid}/instances")]
    public async Task<IActionResult> GetInstancesForDefinition(Guid id, CancellationToken ct)
        => Ok(await _workflows.GetInstancesForDefinition(id, ct));

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken ct)
        => Ok(await _workflows.GetDashboard(ct));

    [HttpGet("pending")]
    public async Task<IActionResult> GetPending(CancellationToken ct)
    {
        var allUsers = await _users.GetForOrganisation(_tenant.TenantId, ct);
        var callerSummary = allUsers.FirstOrDefault(u => u.Id == _currentUser.UserId);
        if (callerSummary is null) return Ok(Array.Empty<object>());
        return Ok(await _workflows.GetPendingInstances(callerSummary.Email, callerSummary.RoleName, ct));
    }

    [HttpGet("instances/by-entity")]
    public async Task<IActionResult> GetInstanceByEntity([FromQuery] string entityType, [FromQuery] Guid entityId, CancellationToken ct)
    {
        var i = await _workflows.GetInstanceByEntity(entityType, entityId, ct);
        return Ok(i);
    }

    [HttpGet("instances/{id:guid}")]
    public async Task<IActionResult> GetInstance(Guid id, CancellationToken ct)
    {
        var i = await _workflows.GetInstance(id, ct);
        return i is null ? NotFound() : Ok(i);
    }

    [HttpPost("instances")]
    public async Task<IActionResult> StartWorkflow([FromBody] StartWorkflowRequest request, CancellationToken ct)
    {
        var id = await _workflows.StartWorkflow(
            _tenant.TenantId, request.EntityType, request.EntityId,
            request.Amount, _currentUser.UserId, request.EntityRef, ct);

        if (id is null) return Ok(new { started = false });

        _ = NotifyStepApproversAsync(id.Value, ct);

        return Ok(new { started = true, id });
    }

    [HttpPost("instances/{id:guid}/decide")]
    public async Task<IActionResult> Decide(Guid id, [FromBody] DecideOnlyRequest request, CancellationToken ct)
    {
        var instance = await _workflows.GetInstance(id, ct);
        if (instance is null) return NotFound();
        if (instance.Status != "Pending") return BadRequest(new { error = "Instance is not pending." });

        var def = await _workflows.GetDefinition(instance.DefinitionId, ct);
        var step = def?.Steps.FirstOrDefault(s => s.StepOrder == instance.CurrentStepOrder);
        if (step is null) return BadRequest(new { error = "Step not found." });

        var allUsers = await _users.GetForOrganisation(_tenant.TenantId, ct);
        var callerSummary = allUsers.FirstOrDefault(u => u.Id == _currentUser.UserId);
        if (callerSummary is null) return Forbid();

        var callerEmail = callerSummary.Email.ToLowerInvariant();
        var callerRole = callerSummary.RoleName ?? "";
        bool isApprover = step.ApproverType == "Role"
            ? step.ApproverId.Equals(callerRole, StringComparison.OrdinalIgnoreCase)
            : step.ApproverId.ToLowerInvariant()
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Contains(callerEmail);

        // Check delegation: caller may be acting on behalf of a delegated approver
        string actorEmail = callerSummary.Email;
        if (!isApprover && step.ApproverType == "User")
        {
            var delegators = await _workflows.GetActiveDelegators(_tenant.TenantId, callerEmail, ct);
            if (delegators.Count > 0)
            {
                var approverList = step.ApproverId
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                var delegatedApprover = approverList.FirstOrDefault(a =>
                    delegators.Any(d => d.Equals(a, StringComparison.OrdinalIgnoreCase)));
                if (delegatedApprover is not null)
                {
                    isApprover = true;
                    actorEmail = delegatedApprover; // record decision under delegator's identity
                }
            }
        }

        if (!isApprover) return Forbid();

        // For parallel steps, block duplicate votes
        if (step.IsParallel && instance.Decisions.Any(d =>
            d.StepOrder == instance.CurrentStepOrder &&
            d.ActorId.Equals(actorEmail, StringComparison.OrdinalIgnoreCase)))
            return BadRequest(new { error = "You have already voted on this step." });

        await _workflows.Decide(id, actorEmail, new DecideRequest(request.Decision, request.Notes), ct);

        var updated = await _workflows.GetInstance(id, ct);

        // Dispatch outcome to the owning entity
        if (updated is not null)
        {
            try
            {
                if (updated.Status == "Approved")
                {
                    if (updated.EntityType == "SalesOrder")
                        await _sales.ConfirmOrder(updated.EntityId, ct);
                    else if (updated.EntityType == "PurchaseOrder")
                        await _purchasing.ApproveOrder(updated.EntityId, ct);
                    // HR / other entity types: status is signalled via the workflow instance itself;
                    // each module queries GetInstanceByEntity to read the outcome
                }
                else if (updated.Status == "Rejected")
                {
                    if (updated.EntityType == "SalesOrder")
                        await _sales.RejectOrder(updated.EntityId, "Rejected by workflow", ct);
                    // Other modules read the rejected instance via GetInstanceByEntity
                }
            }
            catch { /* entity may already be in target state */ }
        }

        if (updated is not null)
        {
            if (updated.Status is "Approved" or "Rejected")
            {
                if (updated.SubmittedByUserId.HasValue)
                    _ = _notifications.Create(
                        _tenant.TenantId, updated.SubmittedByUserId.Value,
                        $"Workflow {updated.Status}: {updated.DefinitionName}",
                        $"{callerSummary.FirstName} {callerSummary.LastName} {updated.Status.ToLower()} the {updated.EntityType} workflow.",
                        updated.EntityType switch {
                            "SalesOrder"     => "/sales/orders",
                            "PurchaseOrder"  => "/purchasing/orders",
                            "HrLeaveRequest" => "/hr/leave",
                            "HrExpenseClaim" => "/hr/expenses",
                            "Contract"       => "/sales/contracts",
                            _                => "/workflows/pending"
                        },
                        NotificationCategory.WorkflowDecision, ct);
            }
            else
            {
                _ = NotifyStepApproversAsync(id, ct);
            }
        }

        return NoContent();
    }

    [HttpGet("pending-entity-ids")]
    public async Task<IActionResult> GetPendingEntityIds([FromQuery] string entityType, CancellationToken ct)
    {
        var ids = await _workflows.GetPendingEntityIds(entityType, _tenant.TenantId, ct);
        return Ok(ids);
    }

    // ── Delegation endpoints ───────────────────────────────────────────────

    [HttpGet("delegations")]
    public async Task<IActionResult> GetDelegations(CancellationToken ct)
        => Ok(await _workflows.GetDelegations(_tenant.TenantId, ct));

    [HttpPost("delegations")]
    public async Task<IActionResult> CreateDelegation([FromBody] CreateDelegationRequest request, CancellationToken ct)
        => Ok(new { id = await _workflows.CreateDelegation(_tenant.TenantId, request, ct) });

    [HttpDelete("delegations/{id:guid}")]
    public async Task<IActionResult> DeleteDelegation(Guid id, CancellationToken ct)
    {
        await _workflows.DeleteDelegation(id, ct);
        return NoContent();
    }

    // ── Escalation endpoint ────────────────────────────────────────────────

    [HttpGet("instances/overdue")]
    public async Task<IActionResult> GetOverdueInstances(CancellationToken ct)
        => Ok(await _workflows.GetOverdueInstances(ct));

    private async Task NotifyStepApproversAsync(Guid instanceId, CancellationToken ct)
    {
        try
        {
            var instance = await _workflows.GetInstance(instanceId, ct);
            if (instance is null) return;
            var def = await _workflows.GetDefinition(instance.DefinitionId, ct);
            var step = def?.Steps.FirstOrDefault(s => s.StepOrder == instance.CurrentStepOrder);
            if (step is null) return;

            var allUsers = await _users.GetForOrganisation(_tenant.TenantId, ct);
            var link = "/workflows/pending";

            if (step.ApproverType == "Role")
            {
                var approvers = allUsers.Where(u => u.IsActive &&
                    u.RoleName.Equals(step.ApproverId, StringComparison.OrdinalIgnoreCase));
                foreach (var u in approvers)
                    await _notifications.Create(_tenant.TenantId, u.Id,
                        $"Workflow Approval Required: {instance.DefinitionName}",
                        $"{instance.EntityType} requires your approval at step \"{step.StepName}\".",
                        link, NotificationCategory.WorkflowApprovalRequested, ct);
            }
            else
            {
                var emails = step.ApproverId.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                foreach (var email in emails)
                {
                    var u = allUsers.FirstOrDefault(x => x.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
                    if (u is not null)
                        await _notifications.Create(_tenant.TenantId, u.Id,
                            $"Workflow Approval Required: {instance.DefinitionName}",
                            $"{instance.EntityType} requires your approval at step \"{step.StepName}\".",
                            link, NotificationCategory.WorkflowApprovalRequested, ct);
                }
            }
        }
        catch { /* non-critical */ }
    }
}

public record StartWorkflowRequest(string EntityType, Guid EntityId, decimal? Amount, string? EntityRef = null);
public record DecideOnlyRequest(string Decision, string? Notes);
