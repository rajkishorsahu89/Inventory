using ERP.Modules.Tax.Application.ProfessionalTaxSlabs;
using ERP.Modules.Tax.Application.ProfessionalTaxSlabs.CreateProfessionalTaxSlab;
using ERP.Modules.Tax.Application.ProfessionalTaxSlabs.DeleteProfessionalTaxSlab;
using ERP.Modules.Tax.Application.ProfessionalTaxSlabs.GetProfessionalTaxSlabs;
using ERP.Modules.Tax.Application.ProfessionalTaxSlabs.UpdateProfessionalTaxSlab;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Tax;

[ApiController]
[Route("api/tax/professional-tax-slabs")]
[Authorize]
[RequireModule("TAX")]
public class ProfessionalTaxSlabsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProfessionalTaxSlabsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Tax.View")]
    public async Task<ActionResult<IReadOnlyList<ProfessionalTaxSlabDto>>> GetAll(
        [FromQuery] string? state, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetProfessionalTaxSlabsQuery(state), cancellationToken));

    [HttpPost]
    [RequirePermission("Tax.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateProfessionalTaxSlabCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Tax.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateProfessionalTaxSlabRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateProfessionalTaxSlabCommand(id, body.MinIncome, body.MaxIncome, body.Amount), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Tax.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteProfessionalTaxSlabCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateProfessionalTaxSlabRequest(decimal MinIncome, decimal? MaxIncome, decimal Amount);
