using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Contracts.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/contract-templates")]
[Authorize]
[RequireModule("CONTRACTS")]
[RequirePermission("Contract.View")]
public class ContractTemplatesController : ControllerBase
{
    private readonly IContractsService _contracts;
    private readonly ITenantContext _tenant;

    public ContractTemplatesController(IContractsService contracts, ITenantContext tenant)
    {
        _contracts = contracts;
        _tenant = tenant;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _contracts.GetAllTemplates(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var t = await _contracts.GetTemplateById(id, ct);
        return t is null ? NotFound() : Ok(t);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateContractTemplateRequest request, CancellationToken ct)
    {
        var id = await _contracts.CreateTemplate(_tenant.TenantId, request, ct);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] CreateContractTemplateRequest request, CancellationToken ct)
    {
        await _contracts.UpdateTemplate(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _contracts.DeleteTemplate(id, ct);
        return NoContent();
    }
}
