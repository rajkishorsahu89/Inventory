using ERP.Api.Documents;
using ERP.Modules.HR.Application.Recruitment.Applications;
using ERP.Modules.HR.Application.Recruitment.Offers;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ERP.BuildingBlocks.MultiTenancy;

namespace ERP.Api.Controllers.Hr;

// Admin side of an offer — extend it and view its status. The candidate's own
// accept/decline actions live on CandidatePortalController instead, under the
// CandidateAuth scheme, never here.
[ApiController]
[Route("api/hr/offers")]
[Authorize]
[RequireModule("HR")]
public class OffersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IEmailSender _emailSender;
    private readonly OfferLetterPdfBuilder _offerLetterPdfBuilder;
    private readonly ITenantContext _tenantContext;

    public OffersController(IMediator mediator, IEmailSender emailSender, OfferLetterPdfBuilder offerLetterPdfBuilder, ITenantContext tenantContext)
    {
        _mediator = mediator;
        _emailSender = emailSender;
        _offerLetterPdfBuilder = offerLetterPdfBuilder;
        _tenantContext = tenantContext;
    }

    [HttpPost]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<Guid>> Extend(ExtendOfferRequest body, CancellationToken cancellationToken)
    {
        var id = await _mediator.Send(
            new ExtendOfferCommand(body.JobApplicationId, body.OfferedCtc, body.ProposedStartDate, body.Notes), cancellationToken);

        var application = await _mediator.Send(new GetJobApplicationQuery(body.JobApplicationId), cancellationToken);
        if (application is not null)
        {
            var subject = $"Your offer for {application.JobPostingTitle}";
            var startText = body.ProposedStartDate is { } start ? $"<p>Proposed start date: <strong>{start:MMM d, yyyy}</strong>.</p>" : "";
            var htmlBody =
                $"<p>Congratulations — you've been extended an offer for <strong>{application.JobPostingTitle}</strong>.</p>" +
                $"<p>Offered CTC: <strong>₹{body.OfferedCtc:N0}</strong>.</p>{startText}" +
                "<p>Log in to your candidate portal to accept or decline.</p>";
            await _emailSender.SendAsync(application.CandidateEmail, subject, htmlBody, cancellationToken, context: "recruitment.offer_extended");
        }

        return Ok(id);
    }

    [HttpGet("application/{jobApplicationId:guid}")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<OfferDto>> GetForApplication(Guid jobApplicationId, CancellationToken cancellationToken)
    {
        var offer = await _mediator.Send(new GetOfferForApplicationQuery(jobApplicationId), cancellationToken);
        return offer is null ? NotFound() : Ok(offer);
    }

    [HttpPost("{offerId:guid}/letter")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> UploadLetter(Guid offerId, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file provided.");

        var ext = Path.GetExtension(file.FileName);
        await using var stream = file.OpenReadStream();
        await _mediator.Send(
            new UploadOfferLetterCommand(_tenantContext.TenantId, offerId, ext, stream, file.FileName), cancellationToken);

        return NoContent();
    }

    [HttpGet("application/{jobApplicationId:guid}/letter")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> GetLetter(Guid jobApplicationId, CancellationToken cancellationToken)
    {
        var offer = await _mediator.Send(new GetOfferForApplicationQuery(jobApplicationId), cancellationToken);
        if (offer?.OfferLetterFileName is not null && offer.Id != default)
        {
            var stream = await _mediator.Send(new DownloadUploadedOfferLetterQuery(offer.Id), cancellationToken);
            if (stream is not null)
                return File(stream, "application/octet-stream", offer.OfferLetterFileName);
        }

        var pdf = await _offerLetterPdfBuilder.Build(jobApplicationId, cancellationToken);
        return pdf is null ? NotFound() : File(pdf, "application/pdf", $"Offer-Letter-{jobApplicationId}.pdf");
    }
}

public record ExtendOfferRequest(Guid JobApplicationId, decimal OfferedCtc, DateOnly? ProposedStartDate, string? Notes);
