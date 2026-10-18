using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Billing;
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

    public BillingController(IBillingService billing, ITenantContext tenant)
    {
        _billing = billing;
        _tenant = tenant;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview()
        => Ok(await _billing.GetOverviewAsync(_tenant.TenantId));

    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans()
        => Ok(await _billing.GetPlansAsync(_tenant.TenantId));

    [HttpPost("plans/order")]
    public async Task<IActionResult> CreatePlanOrder([FromBody] CreatePlanOrderRequest request)
        => Ok(await _billing.CreatePlanOrderAsync(_tenant.TenantId, request));

    [HttpPost("plans/confirm")]
    public async Task<IActionResult> ConfirmPlanPayment([FromBody] ConfirmPlanPaymentRequest request)
    {
        await _billing.ConfirmPlanPaymentAsync(_tenant.TenantId, request);
        return Ok(new { success = true });
    }

    [HttpGet("addons")]
    public async Task<IActionResult> GetAddOns()
        => Ok(await _billing.GetAddOnsAsync(_tenant.TenantId));

    [HttpPost("addons/{moduleCode}/order")]
    public async Task<IActionResult> CreateAddOnOrder(string moduleCode)
        => Ok(await _billing.CreateAddOnOrderAsync(_tenant.TenantId, new CreateAddOnOrderRequest(moduleCode)));

    [HttpPost("addons/{moduleCode}/confirm")]
    public async Task<IActionResult> ConfirmAddOnPayment(string moduleCode, [FromBody] ConfirmPaymentRequest request)
    {
        await _billing.ConfirmAddOnPaymentAsync(_tenant.TenantId, request, moduleCode);
        return Ok(new { success = true });
    }

    [HttpDelete("addons/{moduleCode}")]
    public async Task<IActionResult> DeactivateAddOn(string moduleCode)
    {
        await _billing.DeactivateAddOnAsync(_tenant.TenantId, moduleCode);
        return Ok(new { success = true });
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices()
        => Ok(await _billing.GetInvoicesAsync(_tenant.TenantId));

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
    public async Task<IActionResult> CancelSubscription()
    {
        await _billing.CancelSubscriptionAsync(_tenant.TenantId);
        return Ok(new { success = true });
    }
}
