using ERP.Modules.HR.Application.Holidays;
using ERP.Modules.HR.Application.Holidays.AddHoliday;
using ERP.Modules.HR.Application.Holidays.DeleteHoliday;
using ERP.Modules.HR.Application.Holidays.GetHolidays;
using ERP.Modules.HR.Application.Holidays.UpdateHoliday;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/holidays")]
[Authorize]
[RequireModule("HR")]
public class HolidaysController : ControllerBase
{
    private readonly IMediator _mediator;

    public HolidaysController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Holiday.View")]
    public async Task<ActionResult<IReadOnlyList<HolidayDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetHolidaysQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Holiday.Manage")]
    public async Task<ActionResult<Guid>> Add(AddHolidayCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Holiday.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateHolidayRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateHolidayCommand(id, body.Date, body.Name), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Holiday.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteHolidayCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateHolidayRequest(DateOnly Date, string Name);
