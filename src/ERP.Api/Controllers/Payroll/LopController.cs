using ERP.Modules.Payroll.Application.Lop;
using ERP.Modules.Payroll.Application.Lop.CreateLopEntry;
using ERP.Modules.Payroll.Application.Lop.DeleteLopEntry;
using ERP.Modules.Payroll.Application.Lop.GetLopEntries;
using ERP.Modules.Payroll.Application.Lop.UpdateLopEntry;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

[ApiController]
[Route("api/payroll/lop")]
[Authorize]
[RequireModule("PAYROLL")]
public class LopController : ControllerBase
{
    private readonly IMediator _mediator;

    public LopController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Payroll.View")]
    public async Task<ActionResult<IReadOnlyList<LopEntryDto>>> GetAll(
        [FromQuery] int? month, [FromQuery] int? year, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLopEntriesQuery(month, year), cancellationToken));

    [HttpPost]
    [RequirePermission("Payroll.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateLopEntryCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Payroll.Manage")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLopEntryBody body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateLopEntryCommand(id, body.LopDays, body.Reason), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Payroll.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteLopEntryCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateLopEntryBody(decimal LopDays, string? Reason);
