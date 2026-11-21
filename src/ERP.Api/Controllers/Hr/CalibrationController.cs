using ERP.Modules.HR.Application.Performance.Calibration;
using ERP.Modules.HR.Application.Performance.Calibration.CloseCalibrationSession;
using ERP.Modules.HR.Application.Performance.Calibration.CreateCalibrationSession;
using ERP.Modules.HR.Application.Performance.Calibration.GetCalibrationSession;
using ERP.Modules.HR.Application.Performance.Calibration.GetCalibrationSessions;
using ERP.Modules.HR.Application.Performance.Calibration.SaveCalibrationEntries;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/calibration")]
[Authorize]
[RequireModule("HR")]
public class CalibrationController : ControllerBase
{
    private readonly IMediator _mediator;

    public CalibrationController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Performance.View")]
    public async Task<ActionResult<IReadOnlyList<CalibrationSessionSummaryDto>>> GetAll(CancellationToken ct)
        => Ok(await _mediator.Send(new GetCalibrationSessionsQuery(), ct));

    [HttpGet("{id:guid}")]
    [RequirePermission("Performance.View")]
    public async Task<ActionResult<CalibrationSessionDto>> Get(Guid id, CancellationToken ct)
    {
        var session = await _mediator.Send(new GetCalibrationSessionQuery(id), ct);
        return session is null ? NotFound() : Ok(session);
    }

    [HttpPost]
    [RequirePermission("Performance.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateCalibrationBody body, CancellationToken ct)
    {
        var id = await _mediator.Send(
            new CreateCalibrationSessionCommand(body.Title, body.PeriodStart, body.PeriodEnd), ct);
        return Ok(id);
    }

    [HttpPut("{id:guid}/entries")]
    [RequirePermission("Performance.Manage")]
    public async Task<IActionResult> SaveEntries(Guid id, SaveEntriesBody body, CancellationToken ct)
    {
        await _mediator.Send(new SaveCalibrationEntriesCommand(id,
            body.Entries.Select(e => new CalibrationEntryInput(
                e.EmployeeId, e.OriginalRating, e.CalibratedRating, e.Notes)).ToList()), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission("Performance.Manage")]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new CloseCalibrationSessionCommand(id), ct);
        return NoContent();
    }
}

public record CreateCalibrationBody(string Title, DateOnly PeriodStart, DateOnly PeriodEnd);
public record EntryBody(Guid EmployeeId, decimal OriginalRating, decimal CalibratedRating, string? Notes);
public record SaveEntriesBody(IReadOnlyList<EntryBody> Entries);
