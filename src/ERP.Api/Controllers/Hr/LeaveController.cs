using System.Security.Claims;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees.GetEmployeeUserId;
using ERP.Modules.HR.Application.Leave.ApproveLeave;
using ERP.Modules.HR.Application.Leave.CancelLeave;
using ERP.Modules.HR.Application.Leave.GetAllLeaveRequests;
using ERP.Modules.HR.Application.Leave.EncashLeave;
using ERP.Modules.HR.Application.Leave.GetAllEncashmentRequests;
using ERP.Modules.HR.Application.Leave.GetLeaveBalance;
using ERP.Modules.HR.Application.Leave.GetLeaveEncashmentBalance;
using ERP.Modules.HR.Application.Leave.ProcessEncashmentRequest;
using ERP.Modules.HR.Application.Leave.RejectEncashmentRequest;
using ERP.Modules.HR.Application.Leave.GetLeaveRequest;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Application.Leave.GetPendingLeaveRequests;
using ERP.Modules.HR.Application.Leave.RejectLeave;
using ERP.Modules.HR.Application.Leave.RequestLeave;
using ERP.Modules.HR.Application.Leave.RunLeaveCarryForward;
using ERP.Modules.HR.Application.Team.GetTeamAllLeave;
using ERP.Modules.HR.Application.Team.GetTeamPendingLeave;
using ERP.Modules.Workflows.Application;
using ERP.BuildingBlocks.Identity;
using ERP.Platform.Authorization;
using ERP.Platform.Entitlement;
using ERP.Platform.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/leave")]
[Authorize]
[RequireModule("HR")]
public class LeaveController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly INotificationService _notificationService;
    private readonly IEntitlementService _entitlementService;
    private readonly IWorkflowsService _workflows;
    private readonly ICurrentUserContext _currentUser;

    public LeaveController(IMediator mediator, ITenantContext tenantContext, INotificationService notificationService, IEntitlementService entitlementService, IWorkflowsService workflows, ICurrentUserContext currentUser)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _notificationService = notificationService;
        _entitlementService = entitlementService;
        _workflows = workflows;
        _currentUser = currentUser;
    }

    [HttpPost]
    [RequirePermission("Leave.Request")]
    public async Task<ActionResult<Guid>> Create(RequestLeaveCommand command, CancellationToken cancellationToken)
    {
        var id = await _mediator.Send(command, cancellationToken);
        var entityRef = $"{command.LeaveType} ({command.StartDate:MMM d} – {command.EndDate:MMM d})";
        _ = _workflows.StartWorkflow(_tenantContext.TenantId, "Leave", id, null, _currentUser.UserId, entityRef, cancellationToken);
        return Ok(id);
    }

    [HttpPost("{id:guid}/approve")]
    [RequirePermission("Leave.Approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ApproveLeaveCommand(id), cancellationToken);
        await NotifyEmployee(id, "Leave request approved", "approved", cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("Leave.Approve")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectLeaveCommand(id), cancellationToken);
        await NotifyEmployee(id, "Leave request rejected", "rejected", cancellationToken);
        return NoContent();
    }

    // Not every employee has a linked login yet (LinkEmployeeUser is a separate,
    // optional step — see EmployeesController.LinkUser), so a leave request whose
    // employee has no UserId simply gets no in-app notification; there's no user
    // to deliver it to.
    private async Task NotifyEmployee(Guid leaveRequestId, string title, string verb, CancellationToken cancellationToken)
    {
        var leaveRequest = await _mediator.Send(new GetLeaveRequestQuery(leaveRequestId), cancellationToken);
        if (leaveRequest is null) return;

        var userId = await _mediator.Send(new GetEmployeeUserIdQuery(leaveRequest.EmployeeId), cancellationToken);
        if (userId is null) return;

        var body = $"Your {leaveRequest.LeaveType} leave request ({leaveRequest.StartDate:MMM d} – {leaveRequest.EndDate:MMM d}) was {verb}.";
        await _notificationService.Create(
            _tenantContext.TenantId, userId.Value, title, body, "/hr/leave", NotificationCategory.LeaveDecision, cancellationToken);
    }

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission("Leave.Request")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CancelLeaveCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("employee/{employeeId:guid}")]
    [RequirePermission("Leave.View")]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLeaveRequestsForEmployeeQuery(employeeId), cancellationToken));

    [HttpGet("pending")]
    [RequirePermission("Leave.ApproveTeam")]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> GetPending(CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var orgId = _tenantContext.TenantId;
        var isAdmin = await _entitlementService.HasPermission(userId, orgId, "User.Manage", cancellationToken);
        var query = isAdmin
            ? (IRequest<IReadOnlyList<LeaveRequestDto>>)new GetPendingLeaveRequestsQuery()
            : new GetTeamPendingLeaveQuery();
        return Ok(await _mediator.Send(query, cancellationToken));
    }

    // Admin (Leave.Approve) → all org leave; manager (Leave.ApproveTeam only) → direct reports.
    [HttpGet]
    [RequirePermission("Leave.ApproveTeam")]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> GetAll(CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var orgId = _tenantContext.TenantId;
        var isAdmin = await _entitlementService.HasPermission(userId, orgId, "User.Manage", cancellationToken);
        var query = isAdmin
            ? (IRequest<IReadOnlyList<LeaveRequestDto>>)new GetAllLeaveRequestsQuery()
            : new GetTeamAllLeaveQuery();
        return Ok(await _mediator.Send(query, cancellationToken));
    }

    [HttpGet("employee/{employeeId:guid}/balance")]
    [RequirePermission("Leave.View")]
    public async Task<ActionResult<IReadOnlyList<LeaveBalanceDto>>> GetBalance(
        Guid employeeId, [FromQuery] int? year, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLeaveBalanceQuery(employeeId, year ?? DateTime.UtcNow.Year), cancellationToken));

    [HttpGet("employee/{employeeId:guid}/encashment-balance")]
    [RequirePermission("Leave.View")]
    public async Task<ActionResult<IReadOnlyList<LeaveEncashmentBalanceDto>>> GetEncashmentBalance(
        Guid employeeId, [FromQuery] int? year, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLeaveEncashmentBalanceQuery(employeeId, year ?? DateTime.UtcNow.Year), cancellationToken));

    [HttpPost("employee/{employeeId:guid}/encash")]
    [RequirePermission("Leave.View")]
    public async Task<ActionResult<Guid>> Encash(Guid employeeId, EncashLeaveRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new EncashLeaveCommand(employeeId, body.LeaveType, body.Days), cancellationToken));

    [HttpGet("encashment-requests")]
    [RequirePermission("Leave.View")]
    public async Task<ActionResult<IReadOnlyList<EncashmentRequestDto>>> GetAllEncashmentRequests(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllEncashmentRequestsQuery(), cancellationToken));

    [HttpPost("encashment-requests/{id:guid}/process")]
    [RequirePermission("Leave.Approve")]
    public async Task<IActionResult> ProcessEncashmentRequest(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ProcessEncashmentRequestCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("encashment-requests/{id:guid}/reject")]
    [RequirePermission("Leave.Approve")]
    public async Task<IActionResult> RejectEncashmentRequest(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectEncashmentRequestCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("carry-forward/{year:int}")]
    [RequirePermission("Leave.Admin")]
    public async Task<IActionResult> RunCarryForward(int year, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RunLeaveCarryForwardCommand(year), cancellationToken);
        return NoContent();
    }
}

public record EncashLeaveRequest(string LeaveType, int Days);
