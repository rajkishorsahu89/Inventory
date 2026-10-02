using ERP.Modules.Tax.Application.TaxDeclarations;
using ERP.Modules.Tax.Application.TaxDeclarations.GetAllDeclarations;
using ERP.Modules.Tax.Application.TaxDeclarations.GetPendingDeclarations;
using ERP.Modules.Tax.Application.TaxDeclarations.RejectDeclaration;
using ERP.Modules.Tax.Application.TaxDeclarations.VerifyDeclaration;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Tax;

[ApiController]
[Route("api/tax/declarations")]
[Authorize]
[RequireModule("TAX")]
public class TaxDeclarationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TaxDeclarationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("TaxDeclaration.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeTaxDeclarationDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllDeclarationsQuery(), cancellationToken));

    [HttpGet("pending")]
    [RequirePermission("TaxDeclaration.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeTaxDeclarationDto>>> GetPending(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPendingDeclarationsQuery(), cancellationToken));

    [HttpPost("{id:guid}/verify")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> Verify(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new VerifyDeclarationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> Reject(Guid id, RejectDeclarationRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectDeclarationCommand(id, body.Reason), cancellationToken);
        return NoContent();
    }
}

public record RejectDeclarationRequest(string? Reason);
