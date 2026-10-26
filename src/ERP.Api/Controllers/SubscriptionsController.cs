using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Subscriptions.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/subscriptions")]
[Authorize]
[RequireModule("SUBSCRIPTIONS")]
public class SubscriptionsController : ControllerBase
{
    private readonly ISubscriptionsService _subscriptions;
    private readonly ITenantContext _tenant;

    public SubscriptionsController(ISubscriptionsService subscriptions, ITenantContext tenant)
    {
        _subscriptions = subscriptions;
        _tenant = tenant;
    }

    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans(CancellationToken ct)
        => Ok(await _subscriptions.GetPlans(ct));

    [HttpPost("plans")]
    public async Task<IActionResult> CreatePlan([FromBody] CreatePlanRequest request, CancellationToken ct)
        => Ok(new { id = await _subscriptions.CreatePlan(_tenant.TenantId, request, ct) });

    [HttpPut("plans/{id:guid}")]
    public async Task<IActionResult> UpdatePlan(Guid id, [FromBody] UpdatePlanRequest request, CancellationToken ct)
    {
        await _subscriptions.UpdatePlan(id, request, ct);
        return NoContent();
    }

    [HttpPost("plans/{id:guid}/toggle")]
    public async Task<IActionResult> TogglePlan(Guid id, CancellationToken ct)
    {
        await _subscriptions.TogglePlan(id, ct);
        return NoContent();
    }

    [HttpGet]
    public async Task<IActionResult> GetSubscriptions(CancellationToken ct)
        => Ok(await _subscriptions.GetSubscriptions(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetSubscription(Guid id, CancellationToken ct)
    {
        var s = await _subscriptions.GetSubscription(id, ct);
        return s is null ? NotFound() : Ok(s);
    }

    [HttpPost]
    public async Task<IActionResult> CreateSubscription([FromBody] CreateSubscriptionRequest request, CancellationToken ct)
        => Ok(new { id = await _subscriptions.CreateSubscription(_tenant.TenantId, request, ct) });

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _subscriptions.CancelSubscription(id, ct);
        return NoContent();
    }
}
