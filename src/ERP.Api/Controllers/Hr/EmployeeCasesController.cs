using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.EmployeeCases;
using ERP.Modules.HR.Application.EmployeeCases.CreateEmployeeCase;
using ERP.Modules.HR.Application.EmployeeCases.DismissEmployeeCase;
using ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCase;
using ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCases;
using ERP.Modules.HR.Application.EmployeeCases.ResolveEmployeeCase;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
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
    private readonly ITenantContext _tenantContext;
    private readonly INotificationService _notificationService;

    public EmployeeCasesController(IMediator mediator, ITenantContext tenantContext, INotificationService notificationService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _notificationService = notificationService;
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
        await NotifyIfGrievance(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/dismiss")]
    [RequirePermission("EmployeeCase.Manage")]
    public async Task<IActionResult> Dismiss(Guid id, CloseEmployeeCaseRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DismissEmployeeCaseCommand(id, body.ResolutionNotes), cancellationToken);
        await NotifyIfGrievance(id, cancellationToken);
        return NoContent();
    }

    // Only a Grievance's RaisedByUserId is the subject employee themselves (see
    // EssController.RaiseCase, which hardcodes Type to Grievance) — a disciplinary
    // case's RaisedByUserId is whichever HR staff member opened it, not the
    // employee it's about, so notifying them "your concern was resolved" wouldn't
    // make sense.
    private async Task NotifyIfGrievance(Guid caseId, CancellationToken cancellationToken)
    {
        var employeeCase = await _mediator.Send(new GetEmployeeCaseQuery(caseId), cancellationToken);
        if (employeeCase is null || employeeCase.Type != "Grievance") return;

        await _notificationService.Create(
            _tenantContext.TenantId, employeeCase.RaisedByUserId, "Your concern has an update",
            "HR has responded to the concern you raised — take a look.", "/my-cases",
            NotificationCategory.GrievanceDecision, cancellationToken);
    }
}

public record CreateEmployeeCaseRequest(Guid EmployeeId, string Type, string Description, string? RelatedParty);

public record CloseEmployeeCaseRequest(string ResolutionNotes);
