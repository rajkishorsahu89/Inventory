using ERP.Modules.HR.Application.ShiftRota;
using ERP.Modules.HR.Application.ShiftRota.DeleteShiftRotaEntry;
using ERP.Modules.HR.Application.ShiftRota.GetShiftRota;
using ERP.Modules.HR.Application.ShiftRota.UpsertShiftRotaEntry;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/shift-rota")]
[Authorize]
[RequireModule("HR")]
public class ShiftRotaController : ControllerBase
{
    private readonly IMediator _mediator;

    public ShiftRotaController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<ShiftRotaEntryDto>>> GetByDateRange(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetShiftRotaQuery(from, to), cancellationToken));

    [HttpPut]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> Upsert(UpsertShiftRotaEntryCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpDelete("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteShiftRotaEntryCommand(id), cancellationToken);
        return NoContent();
    }
}
