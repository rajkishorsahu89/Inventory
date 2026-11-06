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
}
