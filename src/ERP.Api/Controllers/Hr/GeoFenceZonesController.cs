using ERP.Modules.HR.Application.GeoFencing;
using ERP.Modules.HR.Application.GeoFencing.CreateGeoFenceZone;
using ERP.Modules.HR.Application.GeoFencing.DeleteGeoFenceZone;
using ERP.Modules.HR.Application.GeoFencing.GetGeoFenceZones;
using ERP.Modules.HR.Application.GeoFencing.UpdateGeoFenceZone;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/geo-fence-zones")]
[Authorize]
[RequireModule("HR")]
public class GeoFenceZonesController : ControllerBase
{
    private readonly IMediator _mediator;

    public GeoFenceZonesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<GeoFenceZoneDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetGeoFenceZonesQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> Create(CreateGeoFenceZoneCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Update(Guid id, UpdateGeoFenceZoneRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateGeoFenceZoneCommand(id, body.Name, body.Latitude, body.Longitude, body.RadiusMeters, body.IsActive, body.BranchId), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteGeoFenceZoneCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateGeoFenceZoneRequest(string Name, double Latitude, double Longitude, int RadiusMeters, bool IsActive, Guid? BranchId = null);
