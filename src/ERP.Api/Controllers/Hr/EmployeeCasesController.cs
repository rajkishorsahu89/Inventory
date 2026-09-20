using ERP.Modules.HR.Application.EmployeeCases;
using ERP.Modules.HR.Application.EmployeeCases.CreateEmployeeCase;
using ERP.Modules.HR.Application.EmployeeCases.DismissEmployeeCase;
using ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCases;
using ERP.Modules.HR.Application.EmployeeCases.ResolveEmployeeCase;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Disciplinary actions (warnings, PIPs, suspensions) and grievances — gated by
// their own EmployeeCase.View/Manage permissions rather than Employee.View/
// Update, deliberately not granted to the Manager or Employee role shapes in
// PlanCatalog: this is materially more sensitive than the rest of a profile, so
// it stays Admin-only by default instead of inheriting the wider visibility
// every other employee sub-resource (documents, onboarding, offboarding) uses.
[ApiController]
[Route("api/hr/employee-cases")]
[Authorize]
[RequireModule("HR")]
public class EmployeeCasesController : ControllerBase
{
    private readonly IMediator _mediator;

    public EmployeeCasesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("EmployeeCase.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeCaseDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetEmployeeCasesQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("EmployeeCase.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateEmployeeCaseRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new CreateEmployeeCaseCommand(body.EmployeeId, body.Type, body.Description, body.RelatedParty), cancellationToken));

    [HttpPost("{id:guid}/resolve")]
    [RequirePermission("EmployeeCase.Manage")]
    public async Task<IActionResult> Resolve(Guid id, CloseEmployeeCaseRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ResolveEmployeeCaseCommand(id, body.ResolutionNotes), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/dismiss")]
    [RequirePermission("EmployeeCase.Manage")]
    public async Task<IActionResult> Dismiss(Guid id, CloseEmployeeCaseRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DismissEmployeeCaseCommand(id, body.ResolutionNotes), cancellationToken);
        return NoContent();
    }
}

public record CreateEmployeeCaseRequest(Guid EmployeeId, string Type, string Description, string? RelatedParty);

public record CloseEmployeeCaseRequest(string ResolutionNotes);
