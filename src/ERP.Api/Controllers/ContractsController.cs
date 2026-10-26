using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Contracts.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/contracts")]
[Authorize]
[RequireModule("CONTRACTS")]
public class ContractsController : ControllerBase
{
    private readonly IContractsService _contracts;
    private readonly ITenantContext _tenant;

    public ContractsController(IContractsService contracts, ITenantContext tenant)
    {
        _contracts = contracts;
        _tenant = tenant;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _contracts.GetAll(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var c = await _contracts.GetById(id, ct);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateContractRequest request, CancellationToken ct)
        => Ok(new { id = await _contracts.Create(_tenant.TenantId, request, ct) });

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateContractRequest request, CancellationToken ct)
    {
        await _contracts.Update(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/sign")]
    public async Task<IActionResult> Sign(Guid id, CancellationToken ct)
    {
        await _contracts.Sign(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/terminate")]
    public async Task<IActionResult> Terminate(Guid id, CancellationToken ct)
    {
        await _contracts.Terminate(id, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _contracts.Delete(id, ct);
        return NoContent();
    }

    [HttpGet("renewal-due")]
    public async Task<IActionResult> GetRenewalDue([FromQuery] int withinDays = 30, CancellationToken ct = default)
        => Ok(await _contracts.GetDueForRenewal(withinDays, ct));
}
