using ERP.Modules.HR.Application.Recruitment.Candidates;
using ERP.Modules.HR.Application.Recruitment.Candidates.UpdateCandidate;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/candidates")]
[Authorize]
[RequireModule("HR")]
public class CandidatesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CandidatesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Recruitment.View")]
    public async Task<ActionResult<IReadOnlyList<CandidateDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetCandidatesQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateCandidateCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateCandidateRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateCandidateCommand(id, body.FirstName, body.LastName, body.Phone), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/resume")]
    [RequirePermission("Recruitment.Manage")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> UploadResume(Guid id, [FromForm] UploadResumeForm form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new { error = "No file was uploaded." });

        await using var stream = form.File.OpenReadStream();
        await _mediator.Send(new UploadCandidateResumeCommand(id, form.File.FileName, form.File.Length, stream), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/resume")]
    [RequirePermission("Recruitment.View")]
    public async Task<IActionResult> DownloadResume(Guid id, CancellationToken cancellationToken)
    {
        var download = await _mediator.Send(new DownloadCandidateResumeQuery(id), cancellationToken);
        return download is null ? NotFound() : File(download.Content, "application/octet-stream", download.FileName);
    }
}

public class UploadResumeForm
{
    public IFormFile? File { get; set; }
}

public record UpdateCandidateRequest(string FirstName, string LastName, string? Phone);
