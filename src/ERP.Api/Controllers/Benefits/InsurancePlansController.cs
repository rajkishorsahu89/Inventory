using ERP.Modules.Benefits.Application.InsuranceEnrollments;
using ERP.Modules.Benefits.Application.InsuranceEnrollments.CancelEnrollment;
using ERP.Modules.Benefits.Application.InsuranceEnrollments.EnrolInInsurance;
using ERP.Modules.Benefits.Application.InsuranceEnrollments.GetAllEnrollments;
using ERP.Modules.Benefits.Application.InsurancePlans;
using ERP.Modules.Benefits.Application.InsurancePlans.ActivatePlan;
using ERP.Modules.Benefits.Application.InsurancePlans.CreatePlan;
using ERP.Modules.Benefits.Application.InsurancePlans.DeactivatePlan;
using ERP.Modules.Benefits.Application.InsurancePlans.GetPlans;
using ERP.Modules.Benefits.Application.InsurancePlans.UpdatePlan;
using ERP.Modules.Benefits.Domain.InsurancePlans;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Benefits;

// Admin-managed catalog of insurance plans — same shape as PfProfilesController/
// EsiProfilesController next door, new Insurance.View/Insurance.Manage codes
// rather than reusing Pf.*/Esi.* (those are statutory-scheme-specific, this is a
// different concern).
[ApiController]
[Route("api/benefits/insurance-plans")]
[Authorize]
[RequireModule("BENEFITS")]
public class InsurancePlansController : ControllerBase
{
    private readonly IMediator _mediator;

    public InsurancePlansController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Insurance.View")]
    public async Task<ActionResult<IReadOnlyList<PlanDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPlansQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Insurance.Manage")]
    public async Task<ActionResult<Guid>> Create(CreatePlanCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Insurance.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdatePlanRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdatePlanCommand(id, body.Name, body.Provider, body.Type, body.CoverageAmount, body.MonthlyPremium), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [RequirePermission("Insurance.Manage")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeactivatePlanCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [RequirePermission("Insurance.Manage")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ActivatePlanCommand(id), cancellationToken);
        return NoContent();
    }

    // Org-wide view of who's enrolled in what — a benefits admin's "roster," not
    // an individual employee's own view (see EssController's insurance/enrollments
    // for that).
    [HttpGet("enrollments")]
    [RequirePermission("Insurance.View")]
    public async Task<ActionResult<IReadOnlyList<EnrollmentDto>>> GetAllEnrollments(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllEnrollmentsQuery(), cancellationToken));

    // Admin-initiated enrollment — bypasses ESS self-enrol flow for onboarding or
    // corrections. Uses the same command as ESS enrol (same domain rules apply);
    // gated on Insurance.Manage rather than Insurance.Enrol so only admins reach it.
    [HttpPost("enrollments")]
    [RequirePermission("Insurance.Manage")]
    public async Task<ActionResult<Guid>> AdminEnroll([FromBody] AdminEnrollRequest request, CancellationToken cancellationToken)
    {
        var id = await _mediator.Send(new EnrolInInsuranceCommand(request.EmployeeId, request.PlanId), cancellationToken);
        return Ok(id);
    }

    [HttpPost("enrollments/{enrollmentId:guid}/cancel")]
    [RequirePermission("Insurance.Manage")]
    public async Task<IActionResult> AdminCancelEnrollment(Guid enrollmentId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CancelEnrollmentCommand(enrollmentId), cancellationToken);
        return NoContent();
    }
}

public record UpdatePlanRequest(string Name, string Provider, InsurancePlanType Type, decimal CoverageAmount, decimal MonthlyPremium);

public record AdminEnrollRequest(Guid EmployeeId, Guid PlanId);
