using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Finance.Application;
using ERP.Modules.Subscriptions.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using ERP.Platform.Entitlement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/subscriptions")]
[Authorize]
[RequireModule("SUBSCRIPTIONS")]
[RequirePermission("Subscription.View")]
public class SubscriptionsController : ControllerBase
{
    private readonly ISubscriptionsService _subscriptions;
    private readonly ITenantContext _tenant;
    private readonly IEmailSender _email;
    private readonly IFinanceService _finance;
    private readonly IEntitlementService _entitlement;

    public SubscriptionsController(ISubscriptionsService subscriptions, ITenantContext tenant, IEmailSender email, IFinanceService finance, IEntitlementService entitlement)
    {
        _subscriptions = subscriptions;
        _tenant = tenant;
        _email = email;
        _finance = finance;
        _entitlement = entitlement;
    }

    // ── Plans ─────────────────────────────────────────────────────────────────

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

    [HttpDelete("plans/{id:guid}")]
    public async Task<IActionResult> DeletePlan(Guid id, CancellationToken ct)
    {
        await _subscriptions.DeletePlan(id, ct);
        return NoContent();
    }

    // ── Subscriptions ─────────────────────────────────────────────────────────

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

    [HttpPost("{id:guid}/pause")]
    public async Task<IActionResult> Pause(Guid id, CancellationToken ct)
    {
        await _subscriptions.PauseSubscription(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/resume")]
    public async Task<IActionResult> Resume(Guid id, CancellationToken ct)
    {
        await _subscriptions.ResumeSubscription(id, ct);
        return NoContent();
    }

    // ── History ───────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken ct)
        => Ok(await _subscriptions.GetHistory(id, ct));

    // ── Payments ──────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/payments")]
    public async Task<IActionResult> GetPayments(Guid id, CancellationToken ct)
        => Ok(await _subscriptions.GetPayments(id, ct));

    [HttpPost("{id:guid}/payments")]
    public async Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordPaymentRequest request, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscription(id, ct);
        if (sub is null) return NotFound();

        await _subscriptions.RecordPayment(_tenant.TenantId, id, request, ct);

        // Best-effort: post a journal entry to Finance if the module is entitled
        if (await _entitlement.HasModule(_tenant.TenantId, "FINANCE", ct))
        {
            var description = $"Subscription payment — {sub.CustomerName} / {sub.PlanName} ({request.BillingPeriod})";
            await _finance.TryPostAutoJournalAsync(_tenant.TenantId, description, $"SUB-{id:N}",
            [
                new AutoJournalLine("Asset", request.Amount, 0),   // Debit: Cash/Bank
                new AutoJournalLine("Revenue", 0, request.Amount), // Credit: Revenue
            ], ct);
        }

        return NoContent();
    }

    // ── Reminder ──────────────────────────────────────────────────────────────

    [HttpPost("{id:guid}/send-reminder")]
    public async Task<IActionResult> SendReminder(Guid id, [FromBody] SendReminderRequest request, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscription(id, ct);
        if (sub is null) return NotFound();

        var body = $"""
            <p>Dear {sub.CustomerName},</p>
            <p>This is a reminder that your payment of <strong>₹{sub.Price:N0}</strong> for your
            <strong>{sub.PlanName}</strong> subscription ({sub.BillingCycle}) is due.</p>
            <p>Your current billing period ends on <strong>{sub.CurrentPeriodEnd:MMMM dd, yyyy}</strong>.</p>
            <p>Please ensure your payment is made to avoid any interruption in service.</p>
            <p>Thank you.</p>
            """;

        await _email.SendAsync(request.Email, $"Payment Reminder – {sub.PlanName} Subscription", body, ct, context: "subscription.payment_reminder");
        await _subscriptions.AddHistory(_tenant.TenantId, id, "ReminderSent", $"Payment reminder sent to {request.Email}", null, ct);
        return NoContent();
    }
}

public record SendReminderRequest(string Email);
