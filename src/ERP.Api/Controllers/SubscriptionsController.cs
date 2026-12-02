using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Contracts.Application;
using ERP.Modules.Finance.Application;
using ERP.Modules.Sales.Application;
using ERP.Modules.Subscriptions.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using ERP.Platform.Entitlement;
using ERP.Platform.Notifications;
using ERP.Platform.Organisations;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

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
    private readonly IEmailTemplateService _emailTemplates;
    private readonly IFinanceService _finance;
    private readonly IEntitlementService _entitlement;
    private readonly IOrganisationProfileService _orgProfile;
    private readonly ISalesService _sales;
    private readonly IContractsService _contracts;
    private readonly INotificationService _notifications;
    private readonly IUserService _users;
    private readonly string _webBaseUrl;

    public SubscriptionsController(ISubscriptionsService subscriptions, ITenantContext tenant, IEmailSender email,
        IEmailTemplateService emailTemplates, IFinanceService finance, IEntitlementService entitlement,
        IOrganisationProfileService orgProfile, ISalesService sales, IContractsService contracts,
        INotificationService notifications, IUserService users, IConfiguration config)
    {
        _subscriptions = subscriptions;
        _tenant = tenant;
        _email = email;
        _emailTemplates = emailTemplates;
        _finance = finance;
        _entitlement = entitlement;
        _orgProfile = orgProfile;
        _sales = sales;
        _contracts = contracts;
        _notifications = notifications;
        _users = users;
        _webBaseUrl = config["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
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

    // ── Upgrade / downgrade ───────────────────────────────────────────────────

    [HttpPost("{id:guid}/change-plan")]
    [RequirePermission("Subscription.Manage")]
    public async Task<IActionResult> ChangePlan(Guid id, [FromBody] ChangePlanRequest request, CancellationToken ct)
    {
        await _subscriptions.ChangePlan(id, _tenant.TenantId, request, ct);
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

    // ── Dunning ───────────────────────────────────────────────────────────────

    [HttpPost("payments/{id:guid}/retry")]
    [RequirePermission("Subscription.Manage")]
    public async Task<IActionResult> RetryPayment(Guid id, CancellationToken ct)
    {
        await _subscriptions.RetryFailedPayment(id, ct);
        return NoContent();
    }

    [HttpGet("dunning/queue")]
    public async Task<IActionResult> GetDunningQueue(CancellationToken ct)
        => Ok(await _subscriptions.GetDunningQueue(ct));

    [HttpGet("{id:guid}/dunning")]
    public async Task<IActionResult> GetDunningLogs(Guid id, CancellationToken ct)
    {
        var payments = await _subscriptions.GetPayments(id, ct);
        var logs = new List<SubscriptionDunningLogDto>();
        foreach (var p in payments.Where(p => p.FailedAttempts > 0))
            logs.AddRange(await _subscriptions.GetDunningLogs(p.Id, ct));
        return Ok(logs);
    }

    // ── Revenue recognition ───────────────────────────────────────────────────

    [HttpGet("{id:guid}/revenue")]
    public async Task<IActionResult> GetRevenueEntries(Guid id, CancellationToken ct)
        => Ok(await _subscriptions.GetRevenueEntries(id, ct));

    [HttpPost("revenue/generate")]
    [RequirePermission("Subscription.Manage")]
    public async Task<IActionResult> GenerateRevenueEntries(CancellationToken ct)
    {
        await _subscriptions.GenerateRevenueEntries(_tenant.TenantId, ct);
        return NoContent();
    }

    // ── Self-service portal (unauthenticated) ─────────────────────────────────

    [HttpGet("portal/{token}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPortal(string token, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        var orgTask        = _orgProfile.Get(sub.TenantId, ct);
        var plansTask      = _subscriptions.GetPlansByTenant(sub.TenantId, ct);
        var paymentsTask   = _subscriptions.GetPayments(sub.Id, ct);
        var quotationsTask = _sales.GetQuotationsByCustomerEmail(sub.TenantId, sub.CustomerEmail, ct);
        var contractsTask  = _contracts.GetByPartyName(sub.TenantId, sub.CustomerName, ct);
        var ticketsTask    = _subscriptions.GetSupportTickets(sub.Id, ct);
        await Task.WhenAll(
            orgTask.ContinueWith(_ => { }, CancellationToken.None),
            plansTask.ContinueWith(_ => { }, CancellationToken.None),
            paymentsTask.ContinueWith(_ => { }, CancellationToken.None),
            quotationsTask.ContinueWith(_ => { }, CancellationToken.None),
            contractsTask.ContinueWith(_ => { }, CancellationToken.None),
            ticketsTask.ContinueWith(_ => { }, CancellationToken.None));
        var org        = orgTask.IsCompletedSuccessfully ? orgTask.Result : null;
        var plans      = plansTask.IsCompletedSuccessfully ? plansTask.Result : Array.Empty<SubscriptionPlanDto>();
        var payments   = paymentsTask.IsCompletedSuccessfully ? paymentsTask.Result : Array.Empty<SubscriptionPaymentDto>();
        var quotations = quotationsTask.IsCompletedSuccessfully ? quotationsTask.Result : Array.Empty<SalesQuotationDto>();
        var contracts  = contractsTask.IsCompletedSuccessfully ? contractsTask.Result : Array.Empty<ContractSummaryDto>();
        var tickets    = ticketsTask.IsCompletedSuccessfully ? ticketsTask.Result : Array.Empty<SubscriptionSupportTicketDto>();
        return Ok(new
        {
            sub.Id, sub.CustomerName, sub.CustomerEmail, sub.PlanName, sub.PlanId,
            sub.BillingCycle, sub.Price, sub.Status, sub.CurrentPeriodEnd,
            sub.StartDate, sub.TrialEndsAt, sub.CreatedAt,
            OrgName = org?.Name ?? "StackKit Labs | ERP Platform",
            OrgLogoUrl = org?.LogoUrl,
            OrgEmail = org?.Email,
            Plans = plans,
            Payments = payments,
            Quotations = quotations,
            Contracts = contracts,
            SupportTickets = tickets,
        });
    }

    [HttpPost("portal/{token}/signout")]
    [AllowAnonymous]
    public async Task<IActionResult> PortalSignOut(string token, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        await _subscriptions.RotateSelfServiceToken(sub.Id, ct);
        return NoContent();
    }

    [HttpPost("portal/{token}/cancel")]
    [AllowAnonymous]
    public async Task<IActionResult> PortalCancel(string token, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        if (sub.Status == "Cancelled") return BadRequest(new { error = "Subscription is already cancelled." });
        await _subscriptions.CancelSubscription(sub.Id, ct);
        return NoContent();
    }

    [HttpPost("portal/{token}/support")]
    [AllowAnonymous]
    public async Task<IActionResult> PortalCreateTicket(string token, [FromBody] CreateSupportTicketRequest request, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        var ticketId = await _subscriptions.CreateSupportTicket(sub.TenantId, sub.Id, request, ct);

        // Notify all users who have Subscription.View in this tenant
        _ = Task.Run(async () =>
        {
            try
            {
                var staff = await _users.GetUsersWithPermission(sub.TenantId, "Subscription.View", CancellationToken.None);
                var link = $"/subscriptions/support/{ticketId}";
                var notifyTitle = $"New Support Ticket — {sub.CustomerName}";
                var notifyBody = $"{request.Subject} · Priority: {request.Priority}";
                var emailSubject = $"[Support Ticket] {request.Subject}";
                var emailHtml = $"""
                    <p style="font-family:Inter,sans-serif;font-size:14px;color:#0f172a">
                      A new support ticket has been raised by <strong>{sub.CustomerName}</strong> ({sub.CustomerEmail}).
                    </p>
                    <table cellpadding="0" cellspacing="0" role="presentation"
                           style="width:100%;margin:16px 0;border:1px solid #e2e8f0;border-radius:8px;overflow:hidden">
                      <tr><td style="padding:16px 20px;background:#f8fafc">
                        <p style="margin:0 0 6px;font-size:15px;font-weight:600;color:#0f172a">{request.Subject}</p>
                        <p style="margin:0 0 8px;font-size:13px;color:#64748b">{request.Description}</p>
                        <span style="display:inline-block;padding:3px 10px;border-radius:12px;font-size:12px;
                                     font-weight:600;color:#d97706;background:#fef3c7">Priority: {request.Priority}</span>
                      </td></tr>
                    </table>
                    <a href="{_webBaseUrl}{link}"
                       style="display:inline-block;padding:10px 20px;background:#4f46e5;color:#fff;
                              border-radius:8px;font-size:13px;font-weight:600;text-decoration:none">
                      View Ticket
                    </a>
                    """;

                foreach (var user in staff)
                {
                    await _notifications.Create(sub.TenantId, user.Id, notifyTitle, notifyBody, link,
                        NotificationCategory.SubscriptionTicketRaised, CancellationToken.None);
                    await _email.SendAsync(user.Email, emailSubject, emailHtml, CancellationToken.None,
                        context: "subscription.ticket_raised");
                }
            }
            catch { /* best-effort — never fail the ticket creation */ }
        }, CancellationToken.None);

        return Ok(new { id = ticketId });
    }

    [HttpPut("portal/{token}/support/{ticketId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> PortalUpdateTicket(string token, Guid ticketId, [FromBody] CreateSupportTicketRequest request, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        await _subscriptions.UpdateSupportTicket(ticketId, request, ct);
        return NoContent();
    }

    [HttpGet("portal/{token}/support")]
    [AllowAnonymous]
    public async Task<IActionResult> PortalGetTickets(string token, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        return Ok(await _subscriptions.GetSupportTickets(sub.Id, ct));
    }

    [HttpGet("portal/{token}/support/{ticketId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> PortalGetTicket(string token, Guid ticketId, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        var ticket = await _subscriptions.GetTicket(ticketId, ct);
        if (ticket == null || ticket.SubscriptionId != sub.Id) return NotFound();
        var comments = await _subscriptions.GetTicketComments(ticketId, ct);
        return Ok(new { ticket, comments });
    }

    [HttpPost("portal/{token}/support/{ticketId:guid}/comments")]
    [AllowAnonymous]
    public async Task<IActionResult> PortalAddComment(string token, Guid ticketId, [FromBody] PostCommentBody body, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        var ticket = await _subscriptions.GetTicket(ticketId, ct);
        if (ticket == null || ticket.SubscriptionId != sub.Id) return Forbid();
        var req = new AddTicketCommentRequest(body.Body, sub.CustomerName, "Customer");
        var id = await _subscriptions.AddTicketComment(sub.TenantId, ticketId, req, ct);
        return Ok(new { id });
    }

    [HttpPost("portal/{token}/quotations/{id:guid}/accept")]
    [AllowAnonymous]
    public async Task<IActionResult> PortalAcceptQuotation(string token, Guid id, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        var q = await _sales.GetQuotation(id, ct);
        if (q is null || !string.Equals(q.CustomerEmail, sub.CustomerEmail, StringComparison.OrdinalIgnoreCase))
            return Forbid();
        await _sales.AcceptQuotation(id, ct);
        return NoContent();
    }

    [HttpPost("portal/{token}/quotations/{id:guid}/reject")]
    [AllowAnonymous]
    public async Task<IActionResult> PortalRejectQuotation(string token, Guid id, CancellationToken ct)
    {
        var sub = await _subscriptions.GetSubscriptionByToken(token, ct);
        if (sub is null) return NotFound();
        var q = await _sales.GetQuotation(id, ct);
        if (q is null || !string.Equals(q.CustomerEmail, sub.CustomerEmail, StringComparison.OrdinalIgnoreCase))
            return Forbid();
        await _sales.RejectQuotation(id, ct);
        return NoContent();
    }

    // Admin: support ticket management
    [HttpGet("support")]
    [RequirePermission("Subscription.View")]
    public async Task<IActionResult> GetAllSupportTickets(CancellationToken ct)
        => Ok(await _subscriptions.GetAllSupportTickets(ct));

    [HttpGet("{id:guid}/support")]
    [RequirePermission("Subscription.View")]
    public async Task<IActionResult> GetSubscriptionTickets(Guid id, CancellationToken ct)
        => Ok(await _subscriptions.GetSupportTickets(id, ct));

    [HttpGet("support/{ticketId:guid}")]
    [RequirePermission("Subscription.View")]
    public async Task<IActionResult> GetTicket(Guid ticketId, CancellationToken ct)
    {
        var ticket = await _subscriptions.GetTicket(ticketId, ct);
        if (ticket == null) return NotFound();
        var comments = await _subscriptions.GetTicketComments(ticketId, ct);
        return Ok(new { ticket, comments });
    }

    [HttpPost("support/{ticketId:guid}/comments")]
    [RequirePermission("Subscription.View")]
    public async Task<IActionResult> AddComment(Guid ticketId, [FromBody] PostCommentBody body, CancellationToken ct)
    {
        var user = User.FindFirst("name")?.Value ?? User.FindFirst("sub")?.Value ?? "Staff";
        var req = new AddTicketCommentRequest(body.Body, user, "Staff");
        var id = await _subscriptions.AddTicketComment(_tenant.TenantId, ticketId, req, ct);
        return Ok(new { id });
    }

    [HttpPatch("support/{ticketId:guid}/status")]
    [RequirePermission("Subscription.View")]
    public async Task<IActionResult> UpdateTicketStatus(Guid ticketId, [FromBody] UpdateTicketStatusRequest request, CancellationToken ct)
    {
        await _subscriptions.UpdateTicketStatus(ticketId, request, ct);
        return NoContent();
    }

    // ── Portal: Request Access ─────────────────────────────────────────────────

    [HttpPost("portal/request-access")]
    [AllowAnonymous]
    public async Task<IActionResult> RequestPortalAccess([FromBody] RequestPortalAccessRequest request, CancellationToken ct)
    {
        var subs = await _subscriptions.GetSubscriptionsByEmail(request.Email, ct);
        if (subs.Count > 0)
        {
            var rows = string.Join("", subs.Select(s =>
            {
                var url = $"{_webBaseUrl}/subscriptions/portal/{s.SelfServiceToken}";
                var statusColor = s.Status switch
                {
                    "Active" => "#16a34a",
                    "Trial"  => "#6366f1",
                    "Paused" => "#d97706",
                    _        => "#64748b",
                };
                return $"""
                    <table cellpadding="0" cellspacing="0" role="presentation"
                           style="width:100%;margin-bottom:12px;border:1px solid #e2e8f0;border-radius:8px;overflow:hidden">
                      <tr>
                        <td style="padding:16px 20px;background:#f8fafc">
                          <table cellpadding="0" cellspacing="0" role="presentation" style="width:100%">
                            <tr>
                              <td style="vertical-align:top">
                                <p style="margin:0;font-size:15px;font-weight:600;color:#0f172a">{s.PlanName}</p>
                                <p style="margin:4px 0 0;font-size:13px;color:#64748b">{s.BillingCycle} &middot; ₹{s.Price:N0}</p>
                              </td>
                              <td style="vertical-align:top;text-align:right">
                                <span style="display:inline-block;padding:3px 10px;border-radius:12px;font-size:12px;
                                             font-weight:600;color:{statusColor};background:{statusColor}1a">{s.Status}</span>
                              </td>
                            </tr>
                            <tr>
                              <td colspan="2" style="padding-top:14px">
                                <a href="{url}"
                                   style="display:inline-block;padding:10px 20px;background:#6366f1;color:#ffffff;
                                          font-size:14px;font-weight:600;text-decoration:none;border-radius:6px">
                                  Open My Portal &rarr;
                                </a>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>
                    </table>
                    """;
            }));

            var tenantId = subs[0].TenantId;
            var org = await _orgProfile.Get(tenantId, ct);
            var companyName = org?.Name ?? "StackKit Labs | ERP Platform";

            var (subject, body) = await _emailTemplates.Render(tenantId,
                EmailTemplateCatalog.SubscriptionPortalLinks,
                new Dictionary<string, string>
                {
                    ["CustomerName"]     = subs[0].CustomerName,
                    ["SubscriptionRows"] = rows,
                    ["LinkCount"]        = subs.Count.ToString(),
                    ["CompanyName"]      = companyName,
                    ["OrgLogoUrl"]       = org?.LogoUrl ?? "",
                    ["SenderName"]       = companyName,
                }, ct);

            await _email.SendAsync(request.Email, subject, body, ct, context: "subscription.portal_link_requested");
        }
        // Always return OK to avoid email enumeration
        return Ok(new { message = "If we found subscriptions for that email, a link has been sent." });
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
public record RequestPortalAccessRequest(string Email);
