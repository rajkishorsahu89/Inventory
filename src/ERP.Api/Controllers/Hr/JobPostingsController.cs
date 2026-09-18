using ERP.Modules.HR.Application.Recruitment.Applications;
using ERP.Modules.HR.Application.Recruitment.JobPostings;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/job-postings")]
[Authorize]
[RequireModule("HR")]
public class JobPostingsController : ControllerBase
{
    private readonly IMediator _mediator;

    public JobPostingsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Recruitment.View")]
    public async Task<ActionResult<IReadOnlyList<JobPostingDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetJobPostingsQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Recruitment.View")]
    public async Task<ActionResult<JobPostingDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var posting = await _mediator.Send(new GetJobPostingQuery(id), cancellationToken);
        return posting is null ? NotFound() : Ok(posting);
    }

    [HttpPost]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateJobPostingCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateJobPostingRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(
            new UpdateJobPostingCommand(id, body.Title, body.DepartmentId, body.DesignationId, body.Description, body.EmploymentType, body.PositionsCount),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CloseJobPostingCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reopen")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> Reopen(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReopenJobPostingCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/applications")]
    [RequirePermission("Recruitment.View")]
    public async Task<ActionResult<IReadOnlyList<JobApplicationDto>>> GetApplications(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetApplicationsForPostingQuery(id), cancellationToken));

    [HttpPost("{id:guid}/applications")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<Guid>> AddToPipeline(Guid id, AddToPipelineRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateJobApplicationCommand(id, body.CandidateId, body.Source, body.SourceDetail), cancellationToken));
}

public record UpdateJobPostingRequest(
    string Title, Guid? DepartmentId, Guid? DesignationId, string? Description, string EmploymentType, int PositionsCount);

public record AddToPipelineRequest(Guid CandidateId, string? Source, string? SourceDetail);
