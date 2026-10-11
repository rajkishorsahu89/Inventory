using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Application.SalesGoals;
using ERP.Modules.Crm.Domain.SalesGoals;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/goals")]
[Authorize]
[RequireModule("CRM")]
public class SalesGoalsController : ControllerBase
{
    private readonly ISalesGoalService _service;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public SalesGoalsController(ISalesGoalService service, ITenantContext tenantContext, ICurrentUserContext currentUserContext)
    {
        _service = service;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _service.GetAll(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var goal = await _service.GetById(id, ct);
        return goal is null ? NotFound() : Ok(goal);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGoalRequest request, CancellationToken ct)
    {
        if (!Enum.TryParse<GoalPeriod>(request.Period, out var period))
            return BadRequest("Invalid period. Use 'Monthly' or 'Quarterly'.");

        var id = await _service.Create(
            _tenantContext.TenantId,
            request.UserId,
            period,
            request.PeriodKey,
            request.TargetAmount,
            ct);
        return Ok(new { id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateGoalRequest request, CancellationToken ct)
    {
        await _service.Update(id, request.TargetAmount, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.Delete(id, ct);
        return NoContent();
    }
}

public record CreateGoalRequest(Guid? UserId, string Period, string PeriodKey, decimal TargetAmount);
public record UpdateGoalRequest(decimal TargetAmount);
