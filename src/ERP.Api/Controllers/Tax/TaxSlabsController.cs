using ERP.Modules.Tax.Application.TaxSlabs;
using ERP.Modules.Tax.Application.TaxSlabs.CreateTaxSlab;
using ERP.Modules.Tax.Application.TaxSlabs.DeleteTaxSlab;
using ERP.Modules.Tax.Application.TaxSlabs.GetTaxSlabs;
using ERP.Modules.Tax.Application.TaxSlabs.UpdateTaxSlab;
using ERP.Modules.Tax.Domain.TaxSlabs;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Tax;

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
    [RequirePermission("Tax.View")]
    public async Task<ActionResult<IReadOnlyList<TaxSlabDto>>> GetAll(
        [FromQuery] int? financialYearStartYear,
        [FromQuery] TaxRegime? regime,
        CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTaxSlabsQuery(financialYearStartYear, regime), cancellationToken));

    [HttpPost]
    [RequirePermission("Tax.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateTaxSlabCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Tax.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateTaxSlabRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateTaxSlabCommand(id, body.MinIncome, body.MaxIncome, body.Rate), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Tax.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteTaxSlabCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateTaxSlabRequest(decimal MinIncome, decimal? MaxIncome, decimal Rate);
