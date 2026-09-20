using ERP.Modules.Payroll.Application.SalaryRevisions;
using ERP.Modules.Payroll.Application.SalaryRevisions.ApproveSalaryRevision;
using ERP.Modules.Payroll.Application.SalaryRevisions.GetPendingSalaryRevisions;
using ERP.Modules.Payroll.Application.SalaryRevisions.GetSalaryRevisionsForEmployee;
using ERP.Modules.Payroll.Application.SalaryRevisions.RejectSalaryRevision;
using ERP.Modules.Payroll.Application.SalaryStructures.GetAllSalaryStructures;
using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using ERP.Modules.Payroll.Application.SalaryStructures.SetSalaryStructure;
using ERP.Platform.Authorization;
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

    public SalaryStructuresController(IMediator mediator)
    {
        _mediator = mediator;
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

    [HttpGet("{employeeId:guid}/revisions")]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<IReadOnlyList<SalaryRevisionRequestDto>>> GetRevisionsForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetSalaryRevisionsForEmployeeQuery(employeeId), cancellationToken));

    [HttpPost("revisions/{id:guid}/approve")]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<IActionResult> ApproveRevision(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ApproveSalaryRevisionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("revisions/{id:guid}/reject")]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<IActionResult> RejectRevision(Guid id, RejectSalaryRevisionRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectSalaryRevisionCommand(id, body.RejectionReason), cancellationToken);
        return NoContent();
    }
}

public record RejectSalaryRevisionRequest(string RejectionReason);
