using ERP.Modules.HR.Application.Recruitment.Applications;
using ERP.Modules.HR.Application.Recruitment.Candidates;
using ERP.Modules.HR.Application.Recruitment.Candidates.UpdateCandidate;
using ERP.Modules.HR.Application.Recruitment.DocumentRequests;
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

    [HttpGet("{id:guid}/applications")]
    [RequirePermission("Recruitment.View")]
    public async Task<ActionResult<IReadOnlyList<JobApplicationDto>>> GetApplications(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetApplicationsForCandidateQuery(id), cancellationToken));

    [HttpGet("{id:guid}/resume")]
    [RequirePermission("Recruitment.View")]
    public async Task<IActionResult> DownloadResume(Guid id, CancellationToken cancellationToken)
    {
        var download = await _mediator.Send(new DownloadCandidateResumeQuery(id), cancellationToken);
        return download is null ? NotFound() : File(download.Content, "application/octet-stream", download.FileName);
    }

    [HttpPost("{id:guid}/document-requests")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<Guid>> CreateDocumentRequest(Guid id, CreateDocumentRequestBody body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateDocumentRequestCommand(id, body.Title, body.Description), cancellationToken));

    [HttpGet("{id:guid}/document-requests")]
    [RequirePermission("Recruitment.View")]
    public async Task<ActionResult<IReadOnlyList<CandidateDocumentRequestDto>>> GetDocumentRequests(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetDocumentRequestsQuery(id), cancellationToken));

    [HttpGet("{id:guid}/document-requests/{requestId:guid}/download")]
    [RequirePermission("Recruitment.View")]
    public async Task<IActionResult> DownloadDocument(Guid id, Guid requestId, CancellationToken cancellationToken)
    {
        var download = await _mediator.Send(new DownloadCandidateDocumentQuery(requestId), cancellationToken);
        return download is null ? NotFound() : File(download.Content, "application/octet-stream", download.FileName);
    }

    [HttpDelete("{id:guid}/document-requests/{requestId:guid}/file")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> RemoveDocumentUpload(Guid id, Guid requestId, CancellationToken cancellationToken)
    {
        // HR-side removal: use a dedicated query to verify the request belongs to this candidate
        var requests = await _mediator.Send(new GetDocumentRequestsQuery(id), cancellationToken);
        if (requests.All(r => r.Id != requestId)) return NotFound();
        await _mediator.Send(new RemoveMyDocumentCommand(requestId, id), cancellationToken);
        return NoContent();
    }
}

public class UploadResumeForm
{
    public IFormFile? File { get; set; }
}

public record UpdateCandidateRequest(string FirstName, string LastName, string? Phone);

public record CreateDocumentRequestBody(string Title, string? Description);
