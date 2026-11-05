using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Application.SalaryRevisions;
using ERP.Modules.Payroll.Application.SalaryRevisions.ApproveSalaryRevision;
using ERP.Modules.Payroll.Application.SalaryRevisions.GetPendingSalaryRevisions;
using ERP.Modules.Payroll.Application.SalaryRevisions.GetSalaryRevision;
using ERP.Modules.Payroll.Application.SalaryRevisions.GetSalaryRevisionsForEmployee;
using ERP.Modules.Payroll.Application.SalaryRevisions.RejectSalaryRevision;
using ERP.Modules.Payroll.Application.SalaryStructures.GetAllSalaryStructures;
using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryArrears;
using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using ERP.Modules.Payroll.Application.SalaryStructures.SetSalaryStructure;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

[ApiController]
[Route("api/payroll/salary-structures")]
[Authorize]
[RequireModule("PAYROLL")] // §3.1: PAYROLL requires HR
public class SalaryStructuresController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly INotificationService _notificationService;

    public SalaryStructuresController(IMediator mediator, ITenantContext tenantContext, INotificationService notificationService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _notificationService = notificationService;
    }

    [HttpPost]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<ActionResult<Guid>> Set(SetSalaryStructureCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpGet("{employeeId:guid}")]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<SalaryStructureDto>> Get(Guid employeeId, CancellationToken cancellationToken)
    {
        var structure = await _mediator.Send(new GetSalaryStructureQuery(employeeId), cancellationToken);
        return structure is null ? NotFound() : Ok(structure);
    }

    [HttpGet]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<IReadOnlyList<SalaryStructureDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllSalaryStructuresQuery(), cancellationToken));

    // Approval reuses SalaryStructure.Set — approving a revision is the one thing
    // that actually creates a SalaryStructure row (see
    // ApproveSalaryRevisionCommandHandler), so whoever already has that permission
    // is exactly who should be allowed to approve one.
    [HttpGet("revisions/pending")]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<ActionResult<IReadOnlyList<SalaryRevisionRequestDto>>> GetPendingRevisions(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPendingSalaryRevisionsQuery(), cancellationToken));

    [HttpGet("{employeeId:guid}/arrears")]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<SalaryArrearsDto>> GetArrears(Guid employeeId, [FromQuery] DateOnly effectiveFrom, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetSalaryArrearsQuery(employeeId, effectiveFrom), cancellationToken));

    [HttpGet("{employeeId:guid}/revisions")]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<IReadOnlyList<SalaryRevisionRequestDto>>> GetRevisionsForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetSalaryRevisionsForEmployeeQuery(employeeId), cancellationToken));

    [HttpPost("revisions/{id:guid}/approve")]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<IActionResult> ApproveRevision(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ApproveSalaryRevisionCommand(id), cancellationToken);
        await NotifyRequester(id, "approved", cancellationToken);
        return NoContent();
    }

    [HttpPost("revisions/{id:guid}/reject")]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<IActionResult> RejectRevision(Guid id, RejectSalaryRevisionRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectSalaryRevisionCommand(id, body.RejectionReason), cancellationToken);
        await NotifyRequester(id, "rejected", cancellationToken);
        return NoContent();
    }

    // Notifies the requesting manager (RequestedByUserId), not the employee whose
    // pay is changing — mirrors "did my request get approved" the way
    // LeaveController notifies whoever submitted a request, not a third party.
    // RequestedByUserId is already on the DTO, so unlike the leave/review call
    // sites this needs no separate employee-to-user lookup.
    private async Task NotifyRequester(Guid revisionId, string verb, CancellationToken cancellationToken)
    {
        var revision = await _mediator.Send(new GetSalaryRevisionQuery(revisionId), cancellationToken);
        if (revision is null) return;

        var body = $"The salary revision you requested (effective {revision.EffectiveFrom:MMM d, yyyy}) was {verb}.";
        await _notificationService.Create(
            _tenantContext.TenantId, revision.RequestedByUserId, $"Salary revision {verb}", body, "/hr/my-team",
            NotificationCategory.SalaryRevisionDecision, cancellationToken);
    }
}

public record RejectSalaryRevisionRequest(string RejectionReason);
