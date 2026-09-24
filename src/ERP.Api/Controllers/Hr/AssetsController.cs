using ERP.Modules.HR.Application.Assets;
using ERP.Modules.HR.Application.Assets.CreateAsset;
using ERP.Modules.HR.Application.Assets.GetAssets;
using ERP.Modules.HR.Application.Assets.IssueAsset;
using ERP.Modules.HR.Application.Assets.MarkAssetRepaired;
using ERP.Modules.HR.Application.Assets.RetireAsset;
using ERP.Modules.HR.Application.Assets.ReturnAsset;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Company-owned equipment (laptops, ID cards, SIMs, ...) issued to employees.
// Only current issuance is tracked (see Asset.cs), so "who has what right now" is
// a simple filter — the value here for offboarding is EmployeesController's own
// GET {id}/assets endpoint, which surfaces exactly that for a departing employee.
[ApiController]
[Route("api/hr/assets")]
[Authorize]
[RequireModule("HR")]
public class AssetsController : ControllerBase
{
    private readonly IMediator _mediator;

    public AssetsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Asset.View")]
    public async Task<ActionResult<IReadOnlyList<AssetDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAssetsQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Asset.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateAssetRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new CreateAssetCommand(body.AssetTag, body.Name, body.Category, body.SerialNumber, body.Condition), cancellationToken));

    [HttpPost("{id:guid}/issue")]
    [RequirePermission("Asset.Manage")]
    public async Task<IActionResult> Issue(Guid id, IssueAssetRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new IssueAssetCommand(id, body.EmployeeId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/return")]
    [RequirePermission("Asset.Manage")]
    public async Task<IActionResult> Return(Guid id, ReturnAssetRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReturnAssetCommand(id, body.ConditionOnReturn), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/retire")]
    [RequirePermission("Asset.Manage")]
    public async Task<IActionResult> Retire(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RetireAssetCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/mark-repaired")]
    [RequirePermission("Asset.Manage")]
    public async Task<IActionResult> MarkRepaired(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new MarkAssetRepairedCommand(id), cancellationToken);
        return NoContent();
    }
}

public record CreateAssetRequest(string AssetTag, string Name, string Category, string? SerialNumber, string Condition);

public record IssueAssetRequest(Guid EmployeeId);

public record ReturnAssetRequest(string ConditionOnReturn);
