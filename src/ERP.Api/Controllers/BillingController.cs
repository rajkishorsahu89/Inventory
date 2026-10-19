using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Billing;
using ERP.Platform.Subscriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/billing")]
[Authorize]
public class BillingController : ControllerBase
{
    private readonly IBillingService _billing;
    private readonly ITenantContext _tenant;
    private readonly SubscriptionService _subscriptions;

    public BillingController(IBillingService billing, ITenantContext tenant, SubscriptionService subscriptions)
    {
        _billing = billing;
        _tenant = tenant;
        _subscriptions = subscriptions;
    }

    [HttpGet("overview")]
    [RequirePermission("Billing.View")]
    public async Task<IActionResult> GetOverview()
        => Ok(await _billing.GetOverviewAsync(_tenant.TenantId));

    [HttpGet("plans")]
    [RequirePermission("Billing.View")]
    public async Task<IActionResult> GetPlans()
        => Ok(await _billing.GetPlansAsync(_tenant.TenantId));

    [HttpPost("plans/order")]
    [RequirePermission("Billing.Manage")]
    public async Task<IActionResult> CreatePlanOrder([FromBody] CreatePlanOrderRequest request)
        => Ok(await _billing.CreatePlanOrderAsync(_tenant.TenantId, request));

    [HttpPost("plans/confirm")]
    [RequirePermission("Billing.Manage")]
    public async Task<IActionResult> ConfirmPlanPayment([FromBody] ConfirmPlanPaymentRequest request)
    {
        await _billing.ConfirmPlanPaymentAsync(_tenant.TenantId, request);
        return Ok(new { success = true });
    }

    [HttpGet("addons")]
    [RequirePermission("Billing.View")]
    public async Task<IActionResult> GetAddOns()
        => Ok(await _billing.GetAddOnsAsync(_tenant.TenantId));

    [HttpPost("addons/{moduleCode}/order")]
    [RequirePermission("Billing.Manage")]
    public async Task<IActionResult> CreateAddOnOrder(string moduleCode)
        => Ok(await _billing.CreateAddOnOrderAsync(_tenant.TenantId, new CreateAddOnOrderRequest(moduleCode)));

    [HttpPost("addons/{moduleCode}/confirm")]
    [RequirePermission("Billing.Manage")]
    public async Task<IActionResult> ConfirmAddOnPayment(string moduleCode, [FromBody] ConfirmPaymentRequest request)
    {
        await _billing.ConfirmAddOnPaymentAsync(_tenant.TenantId, request, moduleCode);
        return Ok(new { success = true });
    }

    [HttpDelete("addons/{moduleCode}")]
    [RequirePermission("Billing.Manage")]
    public async Task<IActionResult> DeactivateAddOn(string moduleCode)
    {
        await _billing.DeactivateAddOnAsync(_tenant.TenantId, moduleCode);
        return Ok(new { success = true });
    }

    [HttpGet("invoices")]
    [RequirePermission("Billing.View")]
    public async Task<IActionResult> GetInvoices()
        => Ok(await _billing.GetInvoicesAsync(_tenant.TenantId));

    [HttpPost("refresh-entitlements")]
    public async Task<IActionResult> RefreshEntitlements(CancellationToken ct)
    {
        await _subscriptions.SyncAdminRolePermissionsAsync(_tenant.TenantId, ct);
        return Ok(new { synced = true });
    }

    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook()
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync();
        var signature = Request.Headers["X-Razorpay-Signature"].ToString();

        await _billing.HandleWebhookAsync(payload, signature);
        return Ok();
    }

    [HttpPost("cancel")]
    [RequirePermission("Billing.Manage")]
    public async Task<IActionResult> CancelSubscription()
    {
        await _billing.CancelSubscriptionAsync(_tenant.TenantId);
        return Ok(new { success = true });
    }
}
