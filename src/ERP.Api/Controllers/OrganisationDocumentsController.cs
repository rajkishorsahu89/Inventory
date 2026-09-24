using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Org-wide file repository (policies, templates, contracts, ...) — every
// authenticated tenant user can list and download (no [RequirePermission] on GET,
// same reasoning as AnnouncementsController: everyone in the org needs to be able
// to read the company handbook). Uploading and deleting are gated by
// Organisation.ManageDocuments. Distinct from EmployeesController's document
// endpoints, which are scoped to one employee record.
[ApiController]
[Route("api/organisation/documents")]
[Authorize]
public class OrganisationDocumentsController : ControllerBase
{
    private readonly IOrganisationDocumentService _documentService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public OrganisationDocumentsController(
        IOrganisationDocumentService documentService, ITenantContext tenantContext, ICurrentUserContext currentUserContext)
    {
        _documentService = documentService;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrganisationDocumentDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _documentService.GetAll(_tenantContext.TenantId, cancellationToken));

    [HttpGet("{rootDocumentId:guid}/versions")]
    public async Task<ActionResult<IReadOnlyList<OrganisationDocumentDto>>> GetVersions(Guid rootDocumentId, CancellationToken cancellationToken)
        => Ok(await _documentService.GetVersions(_tenantContext.TenantId, rootDocumentId, cancellationToken));

    [HttpPost]
    [RequirePermission("Organisation.ManageDocuments")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<ActionResult<Guid>> Upload([FromForm] UploadOrganisationDocumentForm form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new { error = "No file was uploaded." });

        await using var stream = form.File.OpenReadStream();
        var documentId = await _documentService.Upload(
            _tenantContext.TenantId, form.File.FileName, form.File.ContentType, form.File.Length, form.Category, stream,
            _currentUserContext.UserId, form.PreviousVersionId, cancellationToken);
        return Ok(documentId);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var download = await _documentService.Download(_tenantContext.TenantId, id, cancellationToken);
        return download is null ? NotFound() : File(download.Content, download.ContentType, download.FileName);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Organisation.ManageDocuments")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _documentService.Delete(_tenantContext.TenantId, id, cancellationToken);
        return NoContent();
    }
}

public class UploadOrganisationDocumentForm
{
    public IFormFile? File { get; set; }
    public string Category { get; set; } = "Other";

    // Set when this upload replaces an existing document — see
    // IOrganisationDocumentService.Upload.
    public Guid? PreviousVersionId { get; set; }
}
