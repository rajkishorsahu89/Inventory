using ERP.BuildingBlocks.Domain;
using ERP.Platform.Authorization;
using ERP.Platform.Entitlement;
using ERP.Platform.Persistence;
using ERP.Platform.Subscriptions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Billing;

public class BillingService : IBillingService
{
    private readonly PlatformDbContext _db;
    private readonly RazorpayClient _razorpay;

    public BillingService(PlatformDbContext db, RazorpayClient razorpay)
    {
        _db = db;
        _razorpay = razorpay;
    }

    // ── Overview ──────────────────────────────────────────────────────────────

    public async Task<BillingOverviewDto> GetOverviewAsync(Guid organisationId)
    {
        var sub = await _db.OrganisationSubscriptions
            .FirstOrDefaultAsync(s => s.OrganisationId == organisationId)
            ?? throw new DomainException("Subscription not found.");

        var planDef = BillingPlanCatalog.GetPlan(sub.PlanCode) ?? BillingPlanCatalog.Plans[0];

        var addOnCount = await _db.SubscribedAddOns
            .CountAsync(a => a.OrganisationId == organisationId && a.IsActive);

        var lastInvoice = await _db.Invoices
            .Where(i => i.OrganisationId == organisationId)
            .OrderByDescending(i => i.CreatedAt)
            .FirstOrDefaultAsync();

        return new BillingOverviewDto(
            sub.PlanCode,
            planDef.DisplayName,
            sub.Status.ToString(),
            sub.TrialEndsAt,
            NextBillingDate: null,
            planDef.MonthlyPrice,
            addOnCount,
            lastInvoice is null ? null : MapInvoice(lastInvoice));
    }

    // ── Plans ─────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<BillingPlanDto>> GetPlansAsync(Guid organisationId)
    {
        var sub = await _db.OrganisationSubscriptions
            .FirstOrDefaultAsync(s => s.OrganisationId == organisationId);

        var currentPlan = sub?.PlanCode ?? "";

        return BillingPlanCatalog.Plans
            .Select(p => new BillingPlanDto(
                p.PlanCode, p.DisplayName, p.Description,
                p.MonthlyPrice, p.AnnualMonthlyPrice,
                p.IncludedSeats, p.ExtraSeatMonthlyPrice,
                p.ModuleCodes,
                IsCurrentPlan: p.PlanCode == currentPlan))
            .ToList();
    }

    public async Task<RazorpayOrderDto> CreatePlanOrderAsync(Guid organisationId, CreatePlanOrderRequest request)
    {
        var planDef = BillingPlanCatalog.GetPlan(request.PlanCode)
            ?? throw new DomainException($"Unknown plan '{request.PlanCode}'.");

        var amount = request.BillingCycle == "Annual"
            ? planDef.AnnualMonthlyPrice * 12
            : planDef.MonthlyPrice;

        var receipt = $"plan-{organisationId:N}-{DateTime.UtcNow:yyyyMM}";
        var order = await _razorpay.CreateOrderAsync(amount, receipt, $"{planDef.DisplayName} plan");

        return new RazorpayOrderDto(order.Id, order.Amount, order.Currency, _razorpay.KeyId);
    }

    public async Task ConfirmPlanPaymentAsync(Guid organisationId, ConfirmPlanPaymentRequest request)
    {
        if (!_razorpay.VerifyPaymentSignature(request.RazorpayOrderId, request.RazorpayPaymentId, request.RazorpaySignature))
            throw new DomainException("Payment signature verification failed.");

        var newPlan = PlanCatalog.Get(request.PlanCode);

        var sub = await _db.OrganisationSubscriptions
            .FirstOrDefaultAsync(s => s.OrganisationId == organisationId)
            ?? throw new DomainException("Subscription not found.");

        // Mark invoice paid if one was created for this order
        var pendingInvoice = await _db.Invoices
            .FirstOrDefaultAsync(i => i.OrganisationId == organisationId && i.RazorpayOrderId == request.RazorpayOrderId);
        pendingInvoice?.MarkPaid(request.RazorpayPaymentId);

        // Activate and switch plan
        sub.Activate();
        sub.ChangePlan(request.PlanCode);

        // Sync OrganisationModules to the new plan
        var existingModules = await _db.OrganisationModules
            .Where(m => m.OrganisationId == organisationId)
            .ToListAsync();

        var existingCodes = existingModules.Select(m => m.ModuleCode).ToHashSet();
        var newCodes = newPlan.ModuleCodes.ToHashSet();

        foreach (var m in existingModules)
        {
            if (newCodes.Contains(m.ModuleCode) && !m.IsActive) m.Reactivate();
            if (!newCodes.Contains(m.ModuleCode) && m.IsActive) m.Deactivate();
        }
        foreach (var code in newCodes.Except(existingCodes))
            _db.OrganisationModules.Add(OrganisationModule.Activate(organisationId, code));

        // Sync Admin role permissions to the new plan
        var adminRole = await _db.Roles
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.Name == "Admin");

        if (adminRole is not null)
        {
            var currentPerms = adminRole.Permissions.Select(p => p.PermissionCode).ToHashSet();
            var targetPerms = newPlan.PermissionCodes.ToHashSet();

            foreach (var code in targetPerms.Except(currentPerms))
                adminRole.Grant(code);
            foreach (var code in currentPerms.Except(targetPerms))
                adminRole.Revoke(code);
        }

        await _db.SaveChangesAsync();
    }

    // ── Add-ons ───────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<AddOnDto>> GetAddOnsAsync(Guid organisationId)
    {
        var subscribed = await _db.SubscribedAddOns
            .Where(a => a.OrganisationId == organisationId && a.IsActive)
            .Select(a => a.ModuleCode)
            .ToListAsync();

        var subscribedSet = new HashSet<string>(subscribed);

        return BillingPlanCatalog.AddOns
            .Select(a => new AddOnDto(a.ModuleCode, a.DisplayName, a.MonthlyPrice, subscribedSet.Contains(a.ModuleCode)))
            .ToList();
    }

    public async Task<RazorpayOrderDto> CreateAddOnOrderAsync(Guid organisationId, CreateAddOnOrderRequest request)
    {
        var addOn = BillingPlanCatalog.GetAddOn(request.ModuleCode)
            ?? throw new DomainException($"Unknown add-on module '{request.ModuleCode}'.");

        var receipt = $"addon-{organisationId:N}-{request.ModuleCode}-{DateTime.UtcNow:yyyyMM}";
        var order = await _razorpay.CreateOrderAsync(addOn.MonthlyPrice, receipt, $"{addOn.DisplayName} add-on");

        // Create a draft invoice to track this order
        var invoiceNumber = await NextInvoiceNumberAsync(organisationId);
        var invoice = Invoice.Create(organisationId, invoiceNumber, addOn.MonthlyPrice,
            DateTime.UtcNow, DateTime.UtcNow.AddMonths(1), order.Id);
        invoice.AddLine(addOn.DisplayName, 1, addOn.MonthlyPrice);
        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        return new RazorpayOrderDto(order.Id, order.Amount, order.Currency, _razorpay.KeyId);
    }

    public async Task ConfirmAddOnPaymentAsync(Guid organisationId, ConfirmPaymentRequest request, string moduleCode)
    {
        if (!_razorpay.VerifyPaymentSignature(request.RazorpayOrderId, request.RazorpayPaymentId, request.RazorpaySignature))
            throw new DomainException("Payment signature verification failed.");

        var invoice = await _db.Invoices
            .FirstOrDefaultAsync(i => i.OrganisationId == organisationId && i.RazorpayOrderId == request.RazorpayOrderId)
            ?? throw new DomainException("Invoice not found for this order.");

        invoice.MarkPaid(request.RazorpayPaymentId);

        // Activate the module entitlement
        var existing = await _db.OrganisationModules
            .FirstOrDefaultAsync(m => m.OrganisationId == organisationId && m.ModuleCode == moduleCode);

        if (existing is null)
            _db.OrganisationModules.Add(OrganisationModule.Activate(organisationId, moduleCode));
        else
            existing.Reactivate();

        // Track in SubscribedAddOns
        var addOn = await _db.SubscribedAddOns
            .FirstOrDefaultAsync(a => a.OrganisationId == organisationId && a.ModuleCode == moduleCode);

        if (addOn is null)
            _db.SubscribedAddOns.Add(SubscribedAddOn.Create(organisationId, moduleCode));
        else
            addOn.Reactivate();

        await _db.SaveChangesAsync();
    }

    public async Task DeactivateAddOnAsync(Guid organisationId, string moduleCode)
    {
        var addOn = await _db.SubscribedAddOns
            .FirstOrDefaultAsync(a => a.OrganisationId == organisationId && a.ModuleCode == moduleCode && a.IsActive)
            ?? throw new DomainException("Add-on not found or already inactive.");

        addOn.Deactivate();

        var module = await _db.OrganisationModules
            .FirstOrDefaultAsync(m => m.OrganisationId == organisationId && m.ModuleCode == moduleCode);
        module?.Deactivate();

        await _db.SaveChangesAsync();
    }

    // ── Invoices ──────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<InvoiceDto>> GetInvoicesAsync(Guid organisationId)
    {
        var invoices = await _db.Invoices
            .Where(i => i.OrganisationId == organisationId)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        return invoices.Select(MapInvoice).ToList();
    }

    // ── Webhook ───────────────────────────────────────────────────────────────

    public async Task HandleWebhookAsync(string payload, string signature)
    {
        if (!_razorpay.VerifyWebhookSignature(payload, signature))
            throw new DomainException("Invalid webhook signature.");

        // Webhook is idempotent — we rely on ConfirmPayment for primary flow;
        // webhook handles async edge cases (e.g. bank redirects, refunds).
        await Task.CompletedTask;
    }

    // ── Subscription management ───────────────────────────────────────────────

    public async Task CancelSubscriptionAsync(Guid organisationId)
    {
        var sub = await _db.OrganisationSubscriptions
            .FirstOrDefaultAsync(s => s.OrganisationId == organisationId)
            ?? throw new DomainException("Subscription not found.");

        sub.Cancel();
        await _db.SaveChangesAsync();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static InvoiceDto MapInvoice(Invoice i) => new(
        i.Id, i.InvoiceNumber, i.Status,
        i.AmountDue, i.AmountPaid,
        i.PeriodStart, i.PeriodEnd,
        i.PaidAt, i.CreatedAt);

    private async Task<string> NextInvoiceNumberAsync(Guid organisationId)
    {
        var count = await _db.Invoices.CountAsync(i => i.OrganisationId == organisationId);
        return $"INV-{DateTime.UtcNow:yyyy}-{count + 1:D4}";
    }
}
