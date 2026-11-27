using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Quality.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/quality")]
[Authorize]
[RequireModule("QUALITY")]
[RequirePermission("Quality.View")]
public class QualityController : ControllerBase
{
    private readonly IQualityService _quality;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserContext _currentUser;
    private readonly INotificationService _notifications;

    public QualityController(IQualityService quality, ITenantContext tenant,
        ICurrentUserContext currentUser, INotificationService notifications)
    {
        _quality = quality; _tenant = tenant;
        _currentUser = currentUser; _notifications = notifications;
    }

    [HttpGet("inspections")]
    public async Task<IActionResult> GetInspections(CancellationToken ct) => Ok(await _quality.GetInspections(ct));

    [HttpGet("inspections/{id:guid}")]
    public async Task<IActionResult> GetInspection(Guid id, CancellationToken ct)
    {
        var inspection = await _quality.GetInspection(id, ct);
        return inspection is null ? NotFound() : Ok(inspection);
    }

    [HttpPost("inspections")]
    public async Task<IActionResult> CreateInspection([FromBody] CreateInspectionRequest request, CancellationToken ct)
        => Ok(new { id = await _quality.CreateInspection(_tenant.TenantId, request, ct) });

    [HttpPost("inspections/{id:guid}/close")]
    public async Task<IActionResult> CloseInspection(Guid id, [FromBody] CloseInspectionRequest request, CancellationToken ct)
    {
        await _quality.CloseInspection(id, request, ct);
        if (request.OverallResult == "Failed")
            _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
                "Inspection failed",
                $"An inspection has been closed with result: Failed. A corrective action may be required.",
                "/quality/corrective-actions", NotificationCategory.InspectionFailed, ct);
        return NoContent();
    }

    [HttpGet("corrective-actions")]
    public async Task<IActionResult> GetCorrectiveActions(CancellationToken ct) => Ok(await _quality.GetCorrectiveActions(ct));

    [HttpPost("corrective-actions")]
    public async Task<IActionResult> CreateCorrectiveAction([FromBody] CreateCorrectiveActionRequest request, CancellationToken ct)
        => Ok(new { id = await _quality.CreateCorrectiveAction(_tenant.TenantId, request, ct) });

    [HttpPut("corrective-actions/{id:guid}")]
    public async Task<IActionResult> UpdateCorrectiveAction(Guid id, [FromBody] UpdateCorrectiveActionRequest request, CancellationToken ct)
    {
        await _quality.UpdateCorrectiveAction(id, request, ct);
        return NoContent();
    }

    [HttpPost("corrective-actions/{id:guid}/close")]
    public async Task<IActionResult> CloseCorrectiveAction(Guid id, [FromBody] CloseCorrectiveActionRequest request, CancellationToken ct)
    {
        await _quality.CloseCorrectiveAction(id, request, ct);
        return NoContent();
    }

    [HttpDelete("corrective-actions/{id:guid}")]
    public async Task<IActionResult> DeleteCorrectiveAction(Guid id, CancellationToken ct)
    {
        await _quality.DeleteCorrectiveAction(id, ct);
        return NoContent();
    }

    // ── AQL ───────────────────────────────────────────────────────────────────

    [HttpGet("aql-plans")]
    public async Task<IActionResult> GetAqlPlans(CancellationToken ct) => Ok(await _quality.GetAqlPlans(ct));

    [HttpPost("aql-plans")]
    public async Task<IActionResult> CreateAqlPlan([FromBody] CreateAqlPlanRequest request, CancellationToken ct)
        => Ok(new { id = await _quality.CreateAqlPlan(_tenant.TenantId, request, ct) });

    [HttpDelete("aql-plans/{id:guid}")]
    public async Task<IActionResult> DeleteAqlPlan(Guid id, CancellationToken ct)
    {
        await _quality.DeleteAqlPlan(id, ct);
        return NoContent();
    }

    [HttpPost("inspections/{id:guid}/evaluate-aql")]
    public async Task<IActionResult> EvaluateAql(Guid id, [FromBody] AqlEvaluateRequest request, CancellationToken ct)
        => Ok(await _quality.EvaluateAql(id, request, ct));

    // ── Templates ─────────────────────────────────────────────────────────────

    [HttpGet("templates")]
    public async Task<IActionResult> GetTemplates(CancellationToken ct) => Ok(await _quality.GetTemplates(ct));

    [HttpPost("templates")]
    public async Task<IActionResult> CreateTemplate([FromBody] CreateTemplateRequest request, CancellationToken ct)
        => Ok(new { id = await _quality.CreateTemplate(_tenant.TenantId, request, ct) });

    [HttpPut("templates/{id:guid}")]
    public async Task<IActionResult> UpdateTemplate(Guid id, [FromBody] CreateTemplateRequest request, CancellationToken ct)
    {
        await _quality.UpdateTemplate(id, request, ct);
        return NoContent();
    }

    [HttpDelete("templates/{id:guid}")]
    public async Task<IActionResult> DeleteTemplate(Guid id, CancellationToken ct)
    {
        await _quality.DeleteTemplate(id, ct);
        return NoContent();
    }

    [HttpPost("inspections/{id:guid}/apply-template/{templateId:guid}")]
    public async Task<IActionResult> ApplyTemplate(Guid id, Guid templateId, CancellationToken ct)
    {
        await _quality.ApplyTemplate(id, templateId, ct);
        return NoContent();
    }

    // ── NCR ───────────────────────────────────────────────────────────────────

    [HttpGet("ncrs")]
    public async Task<IActionResult> GetNcrs(CancellationToken ct) => Ok(await _quality.GetNcrs(ct));

    [HttpPost("ncrs")]
    public async Task<IActionResult> CreateNcr([FromBody] CreateNcrRequest request, CancellationToken ct)
        => Ok(new { id = await _quality.CreateNcr(_tenant.TenantId, request, ct) });

    [HttpPut("ncrs/{id:guid}")]
    public async Task<IActionResult> UpdateNcr(Guid id, [FromBody] UpdateNcrRequest request, CancellationToken ct)
    {
        await _quality.UpdateNcr(id, request, ct);
        return NoContent();
    }

    [HttpPost("ncrs/{id:guid}/close")]
    public async Task<IActionResult> CloseNcr(Guid id, [FromBody] CloseNcrRequest request, CancellationToken ct)
    {
        await _quality.CloseNcr(id, request.ClosingNotes, ct);
        return NoContent();
    }

    [HttpDelete("ncrs/{id:guid}")]
    public async Task<IActionResult> DeleteNcr(Guid id, CancellationToken ct)
    {
        await _quality.DeleteNcr(id, ct);
        return NoContent();
    }

    // ── Metrics ───────────────────────────────────────────────────────────────

    [HttpGet("metrics")]
    public async Task<IActionResult> GetMetrics([FromQuery] int year = 0, CancellationToken ct = default)
    {
        if (year == 0) year = DateTime.UtcNow.Year;
        return Ok(await _quality.GetMetrics(year, ct));
    }

    // ── Documents ─────────────────────────────────────────────────────────────

    [HttpGet("documents")]
    public async Task<IActionResult> GetDocuments([FromQuery] string? type, [FromQuery] string? status, CancellationToken ct)
        => Ok(await _quality.GetDocuments(type, status, ct));

    [HttpGet("documents/{id:guid}")]
    public async Task<IActionResult> GetDocument(Guid id, CancellationToken ct)
    {
        var doc = await _quality.GetDocument(id, ct);
        return doc is null ? NotFound() : Ok(doc);
    }

    [HttpPost("documents")]
    public async Task<IActionResult> CreateDocument([FromBody] CreateDocumentRequest request, CancellationToken ct)
        => Ok(new { id = await _quality.CreateDocument(_tenant.TenantId, request, ct) });

    [HttpPut("documents/{id:guid}")]
    public async Task<IActionResult> UpdateDocument(Guid id, [FromBody] UpdateDocumentRequest request, CancellationToken ct)
    {
        await _quality.UpdateDocument(id, request, ct);
        return NoContent();
    }

    [HttpPut("documents/{id:guid}/status")]
    public async Task<IActionResult> ChangeDocumentStatus(Guid id, [FromBody] ChangeDocumentStatusRequest request, CancellationToken ct)
    {
        await _quality.ChangeDocumentStatus(id, request.Status, ct);
        return NoContent();
    }

    [HttpDelete("documents/{id:guid}")]
    public async Task<IActionResult> DeleteDocument(Guid id, CancellationToken ct)
    {
        await _quality.DeleteDocument(id, ct);
        return NoContent();
    }
}

public record CloseNcrRequest(string? ClosingNotes);
public record ChangeDocumentStatusRequest(string Status);
