using ERP.Modules.Payroll.Application.Bonuses;
using ERP.Modules.Payroll.Application.Bonuses.CancelBonus;
using ERP.Modules.Payroll.Application.Bonuses.GetBonuses;
using ERP.Modules.Payroll.Application.Bonuses.GetBonusesForEmployee;
using ERP.Modules.Payroll.Application.Bonuses.GrantBonus;
using ERP.Modules.Payroll.Application.Bonuses.UpdateBonus;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

// Admin-only — a bonus has no employee-facing request/approval workflow, unlike
// Loans and Reimbursements. The grant action itself, gated by Bonus.Manage, is
// the authorization.
[ApiController]
[Route("api/payroll/bonuses")]
[Authorize]
[RequireModule("PAYROLL")]
public class BonusesController : ControllerBase
{
    private readonly IMediator _mediator;

    public BonusesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Bonus.View")]
    public async Task<ActionResult<IReadOnlyList<BonusDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetBonusesQuery(), cancellationToken));

    [HttpGet("employee/{employeeId:guid}")]
    [RequirePermission("Bonus.View")]
    public async Task<ActionResult<IReadOnlyList<BonusDto>>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetBonusesForEmployeeQuery(employeeId), cancellationToken));

    [HttpPost]
    [RequirePermission("Bonus.Manage")]
    public async Task<ActionResult<Guid>> Grant(GrantBonusCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Bonus.Manage")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBonusBody body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateBonusCommand(id, body.Amount, body.Reason), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Bonus.Manage")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CancelBonusCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateBonusBody(decimal Amount, string Reason);
