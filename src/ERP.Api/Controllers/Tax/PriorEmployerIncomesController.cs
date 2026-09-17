using ERP.Modules.Tax.Application.PriorEmployerIncomes;
using ERP.Modules.Tax.Application.PriorEmployerIncomes.AddPriorEmployerIncomeForEmployee;
using ERP.Modules.Tax.Application.PriorEmployerIncomes.GetPendingPriorEmployerIncomes;
using ERP.Modules.Tax.Application.PriorEmployerIncomes.RejectPriorEmployerIncome;
using ERP.Modules.Tax.Application.PriorEmployerIncomes.VerifyPriorEmployerIncome;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Tax;

[ApiController]
[Route("api/tax/prior-employer-incomes")]
[Authorize]
[RequireModule("TAX")]
public class PriorEmployerIncomesController : ControllerBase
{
    private readonly IMediator _mediator;

    public PriorEmployerIncomesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("pending")]
    [RequirePermission("PriorEmployerIncome.View")]
    public async Task<ActionResult<IReadOnlyList<PriorEmployerIncomeDto>>> GetPending(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPendingPriorEmployerIncomesQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("PriorEmployerIncome.Manage")]
    public async Task<ActionResult<Guid>> AddForEmployee(AddPriorEmployerIncomeForEmployeeRequest body, CancellationToken cancellationToken)
    {
        var command = new AddPriorEmployerIncomeForEmployeeCommand(
            body.EmployeeId, body.FinancialYearStartYear, body.EmployerName, body.IncomeEarned, body.TaxDeducted);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    [HttpPost("{id:guid}/verify")]
    [RequirePermission("PriorEmployerIncome.Manage")]
    public async Task<IActionResult> Verify(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new VerifyPriorEmployerIncomeCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("PriorEmployerIncome.Manage")]
    public async Task<IActionResult> Reject(Guid id, RejectPriorEmployerIncomeRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectPriorEmployerIncomeCommand(id, body.Reason), cancellationToken);
        return NoContent();
    }
}

public record AddPriorEmployerIncomeForEmployeeRequest(
    Guid EmployeeId, int FinancialYearStartYear, string EmployerName, decimal IncomeEarned, decimal TaxDeducted);

public record RejectPriorEmployerIncomeRequest(string? Reason);
