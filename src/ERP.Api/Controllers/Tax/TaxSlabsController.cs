using ERP.Modules.Tax.Application.TaxSlabs;
using ERP.Modules.Tax.Application.TaxSlabs.CreateTaxSlab;
using ERP.Modules.Tax.Application.TaxSlabs.DeleteTaxSlab;
using ERP.Modules.Tax.Application.TaxSlabs.GetTaxSlabs;
using ERP.Modules.Tax.Application.TaxSlabs.UpdateTaxSlab;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Tax;

// Reuses SalaryStructure.Set/View rather than adding new TaxSlab.* permission
// codes — same "payroll financial configuration" admin surface, and avoids yet
// another permission-backfill migration for existing orgs' Admin role.
[ApiController]
[Route("api/tax/slabs")]
[Authorize]
[RequireModule("TAX")]
public class TaxSlabsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TaxSlabsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<IReadOnlyList<TaxSlabDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTaxSlabsQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<ActionResult<Guid>> Create(CreateTaxSlabCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<IActionResult> Update(Guid id, UpdateTaxSlabRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateTaxSlabCommand(id, body.MinIncome, body.MaxIncome, body.Rate), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteTaxSlabCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateTaxSlabRequest(decimal MinIncome, decimal? MaxIncome, decimal Rate);
