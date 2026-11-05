using ERP.Api.Documents;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Recruitment.Candidates;
using ERP.Modules.HR.Application.Recruitment.CandidatePortal;
using ERP.Modules.HR.Application.Recruitment.DocumentRequests;
using ERP.Modules.HR.Application.Recruitment.Offers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Careers;

// Authenticated candidate-portal actions — gated purely by the CandidateAuth
// JWT scheme, not by RequireModule/RequirePermission (those check
// RolePermissions rows keyed on a platform User id; a candidate has no such
// row, and the scheme boundary itself is what makes a staff token structurally
// unable to satisfy this controller, see Program.cs). Every action here acts
// only on ICurrentCandidateContext.CandidateId — there is deliberately no
// candidateId route parameter anywhere, so a caller can never even ask for
// someone else's data.
[ApiController]
[Route("api/candidate-portal")]
[Authorize(AuthenticationSchemes = "CandidateAuth")]
public class CandidatePortalController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentCandidateContext _currentCandidate;
    private readonly OfferLetterPdfBuilder _offerLetterPdfBuilder;

    public CandidatePortalController(IMediator mediator, ICurrentCandidateContext currentCandidate, OfferLetterPdfBuilder offerLetterPdfBuilder)
    {
        _mediator = mediator;
        _currentCandidate = currentCandidate;
        _offerLetterPdfBuilder = offerLetterPdfBuilder;
    }

    [HttpGet("me")]
    public async Task<ActionResult<CandidateProfileDto>> GetMe(CancellationToken cancellationToken)
    {
        var profile = await _mediator.Send(new GetMyCandidateProfileQuery(), cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(UpdateMyProfileRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateMyCandidateProfileCommand(body.FirstName, body.LastName, body.Phone), cancellationToken);
        return NoContent();
    }

    [HttpGet("applications")]
    public async Task<ActionResult<IReadOnlyList<MyApplicationDto>>> GetApplications(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyApplicationsQuery(), cancellationToken));

    [HttpPost("me/resume")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> UploadResume([FromForm] UploadResumeForm form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new { error = "No file was uploaded." });

        await using var stream = form.File.OpenReadStream();
        await _mediator.Send(new UploadCandidateResumeCommand(_currentCandidate.CandidateId, form.File.FileName, form.File.Length, stream), cancellationToken);
        return NoContent();
    }

    [HttpGet("me/resume")]
    public async Task<IActionResult> DownloadResume(CancellationToken cancellationToken)
    {
        var download = await _mediator.Send(new DownloadCandidateResumeQuery(_currentCandidate.CandidateId), cancellationToken);
        return download is null ? NotFound() : File(download.Content, "application/octet-stream", download.FileName);
    }

    [HttpGet("applications/{applicationId:guid}/interviews")]
    public async Task<ActionResult<IReadOnlyList<CandidateInterviewDto>>> GetMyInterviews(Guid applicationId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyInterviewsForApplicationQuery(applicationId, _currentCandidate.CandidateId), cancellationToken));

    [HttpPost("interviews/{interviewId:guid}/accept")]
    public async Task<IActionResult> AcceptInterview(Guid interviewId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AcceptInterviewCommand(interviewId, _currentCandidate.CandidateId), cancellationToken);
        return NoContent();
    }

    [HttpPost("interviews/{interviewId:guid}/decline")]
    public async Task<IActionResult> DeclineInterview(Guid interviewId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeclineInterviewCommand(interviewId, _currentCandidate.CandidateId), cancellationToken);
        return NoContent();
    }

    [HttpGet("document-requests")]
    public async Task<ActionResult<IReadOnlyList<CandidateDocumentRequestDto>>> GetMyDocumentRequests(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyDocumentRequestsQuery(_currentCandidate.CandidateId), cancellationToken));

    [HttpPost("document-requests/{requestId:guid}/upload")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> UploadDocument(Guid requestId, [FromForm] UploadDocumentForm form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new { error = "No file was uploaded." });
        await using var stream = form.File.OpenReadStream();
        await _mediator.Send(new UploadCandidateDocumentCommand(requestId, _currentCandidate.CandidateId, form.File.FileName, form.File.Length, stream), cancellationToken);
        return NoContent();
    }

    [HttpGet("document-requests/{requestId:guid}/download")]
    public async Task<IActionResult> DownloadMyDocument(Guid requestId, CancellationToken cancellationToken)
    {
        var requests = await _mediator.Send(new GetMyDocumentRequestsQuery(_currentCandidate.CandidateId), cancellationToken);
        var req = requests.FirstOrDefault(r => r.Id == requestId);
        if (req?.UploadedAt is null) return NotFound();
        var download = await _mediator.Send(new DownloadCandidateDocumentQuery(requestId), cancellationToken);
        return download is null ? NotFound() : File(download.Content, "application/octet-stream", req.OriginalFileName ?? "document");
    }

    [HttpDelete("document-requests/{requestId:guid}/file")]
    public async Task<IActionResult> RemoveMyDocument(Guid requestId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RemoveMyDocumentCommand(requestId, _currentCandidate.CandidateId), cancellationToken);
        return NoContent();
    }

    [HttpGet("applications/{applicationId:guid}/offer")]
    public async Task<ActionResult<OfferDto>> GetMyOffer(Guid applicationId, CancellationToken cancellationToken)
    {
        var offer = await _mediator.Send(new GetMyOfferQuery(applicationId, _currentCandidate.CandidateId), cancellationToken);
        return offer is null ? NotFound() : Ok(offer);
    }

    [HttpPost("applications/{applicationId:guid}/offer/accept")]
    public async Task<IActionResult> AcceptOffer(Guid applicationId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AcceptOfferCommand(applicationId, _currentCandidate.CandidateId), cancellationToken);
        return NoContent();
    }

    [HttpPost("applications/{applicationId:guid}/offer/decline")]
    public async Task<IActionResult> DeclineOffer(Guid applicationId, DeclineOfferRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeclineOfferCommand(applicationId, _currentCandidate.CandidateId, body.Reason), cancellationToken);
        return NoContent();
    }

    // Ownership check via GetMyOfferQuery first, same shape as GetMyOffer above —
    // only once that confirms the offer is both real and this candidate's own is
    // the (unchecked, admin-shared) PDF builder ever invoked.
    [HttpGet("applications/{applicationId:guid}/offer/letter")]
    public async Task<IActionResult> GetMyOfferLetter(Guid applicationId, CancellationToken cancellationToken)
    {
        var offer = await _mediator.Send(new GetMyOfferQuery(applicationId, _currentCandidate.CandidateId), cancellationToken);
        if (offer is null)
            return NotFound();

        var pdf = await _offerLetterPdfBuilder.Build(applicationId, cancellationToken);
        return pdf is null ? NotFound() : File(pdf, "application/pdf", "Offer-Letter.pdf");
    }
}

public record DeclineOfferRequest(string? Reason);

public record UpdateMyProfileRequest(string FirstName, string LastName, string? Phone);

public class UploadResumeForm
{
    public IFormFile? File { get; set; }
}

public class UploadDocumentForm
{
    public IFormFile? File { get; set; }
}
