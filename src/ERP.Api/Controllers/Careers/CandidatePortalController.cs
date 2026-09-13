using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Recruitment.Candidates;
using ERP.Modules.HR.Application.Recruitment.CandidatePortal;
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

    public CandidatePortalController(IMediator mediator, ICurrentCandidateContext currentCandidate)
    {
        _mediator = mediator;
        _currentCandidate = currentCandidate;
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
}

public record UpdateMyProfileRequest(string FirstName, string LastName, string? Phone);

public class UploadResumeForm
{
    public IFormFile? File { get; set; }
}
