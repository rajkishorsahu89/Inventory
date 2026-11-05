using ERP.Modules.HR.Application.Recruitment.Applications;
using ERP.Modules.Payroll.Application.SalaryStructures.SetSalaryStructure;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Flat by application id, not nested under /job-postings/{id} — advancing,
// rejecting, or hiring an application only ever needs its own id, never the
// posting's.
[ApiController]
[Route("api/hr/applications")]
[Authorize]
[RequireModule("HR")]
public class ApplicationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IEmailSender _emailSender;

    public ApplicationsController(IMediator mediator, IEmailSender emailSender)
    {
        _mediator = mediator;
        _emailSender = emailSender;
    }

    [HttpPost("{id:guid}/advance")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> Advance(Guid id, AdvanceStageRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AdvanceApplicationStageCommand(id, body.Stage, body.Notes), cancellationToken);

        var application = await _mediator.Send(new GetJobApplicationQuery(id), cancellationToken);
        if (application is not null)
        {
            await _emailSender.SendAsync(
                application.CandidateEmail,
                $"Update on your {application.JobPostingTitle} application",
                $"<p>Hi {application.CandidateName},</p>" +
                $"<p>Your application for <strong>{application.JobPostingTitle}</strong> has moved to the <strong>{application.Stage}</strong> stage.</p>" +
                "<p>Log in to your candidate portal for the latest status.</p>",
                cancellationToken, context: "recruitment.application_stage_changed");
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> Reject(Guid id, RejectRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectApplicationCommand(id, body.Reason), cancellationToken);

        var application = await _mediator.Send(new GetJobApplicationQuery(id), cancellationToken);
        if (application is not null)
        {
            await _emailSender.SendAsync(
                application.CandidateEmail,
                $"Update on your {application.JobPostingTitle} application",
                $"<p>Hi {application.CandidateName},</p>" +
                $"<p>Thank you for your interest in <strong>{application.JobPostingTitle}</strong>. " +
                "We've decided not to move forward with your application at this time.</p>" +
                "<p>We appreciate the time you invested and wish you the best in your search.</p>",
                cancellationToken, context: "recruitment.application_rejected");
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/hire")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<Guid>> Hire(Guid id, HireRequest body, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new HireApplicationCommand(id, body.DateOfJoining, body.BranchId, body.ManagerId), cancellationToken);

        // Auto-create salary structure from offered CTC using a standard 40/20/40 breakdown.
        var monthly = Math.Round(result.OfferedCtc / 12m, 0);
        var basic = Math.Round(monthly * 0.40m, 0);
        var hra = Math.Round(basic * 0.50m, 0);
        var specialAllowance = monthly - basic - hra;
        await _mediator.Send(new SetSalaryStructureCommand(result.EmployeeId, basic, hra, specialAllowance, body.DateOfJoining), cancellationToken);

        return Ok(result.EmployeeId);
    }

    // Org-wide across every posting — which channels actually produce hires,
    // not a single posting's pipeline. Placed here rather than under
    // JobPostingsController for the same "not scoped to one posting" reason
    // this whole controller is flat by application id.
    [HttpGet("source-summary")]
    [RequirePermission("Recruitment.View")]
    public async Task<ActionResult<IReadOnlyList<ApplicationSourceSummaryDto>>> GetSourceSummary(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetApplicationSourceSummaryQuery(), cancellationToken));
}

public record AdvanceStageRequest(string Stage, string? Notes);

public record RejectRequest(string? Reason);

public record HireRequest(DateOnly DateOfJoining, Guid? BranchId, Guid? ManagerId);
