using ERP.Modules.Subscriptions.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Subscriptions.Infrastructure.Persistence;

public class SubscriptionsService : ISubscriptionsService
{
    private readonly SubscriptionsDbContext _db;

    public SubscriptionsService(SubscriptionsDbContext db) => _db = db;

    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetPlans(CancellationToken ct)
    {
        var rows = await _db.Plans.AsNoTracking()
            .OrderBy(p => p.Name).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<Guid> CreatePlan(Guid tenantId, CreatePlanRequest request, CancellationToken ct)
    {
        var plan = new SubscriptionPlan
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Description = request.Description,
            BillingCycle = request.BillingCycle,
            Price = request.Price,
            TrialDays = request.TrialDays,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Plans.Add(plan);
        await _db.SaveChangesAsync(ct);
        return plan.Id;
    }

    public async Task UpdatePlan(Guid id, UpdatePlanRequest request, CancellationToken ct)
    {
        var plan = await _db.Plans.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Plan not found.");
        plan.Name = request.Name;
        plan.Description = request.Description;
        plan.BillingCycle = request.BillingCycle;
        plan.Price = request.Price;
        plan.TrialDays = request.TrialDays;
        await _db.SaveChangesAsync(ct);
    }

    public async Task TogglePlan(Guid id, CancellationToken ct)
    {
        var plan = await _db.Plans.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Plan not found.");
        plan.IsActive = !plan.IsActive;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SubscriptionDto>> GetSubscriptions(CancellationToken ct)
    {
        var rows = await _db.Subscriptions.AsNoTracking()
            .OrderByDescending(s => s.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<SubscriptionDto?> GetSubscription(Guid id, CancellationToken ct)
    {
        var s = await _db.Subscriptions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return s is null ? null : ToDto(s);
    }

    public async Task<Guid> CreateSubscription(Guid tenantId, CreateSubscriptionRequest request, CancellationToken ct)
    {
        var plan = await _db.Plans.SingleOrDefaultAsync(p => p.Id == request.PlanId, ct)
            ?? throw new InvalidOperationException("Plan not found.");
        var now = DateTime.UtcNow;
        DateTime periodEnd = plan.BillingCycle switch
        {
            "Monthly" => now.AddMonths(1),
            "Quarterly" => now.AddMonths(3),
            "Annual" => now.AddYears(1),
            _ => now.AddMonths(1)
        };
        var status = plan.TrialDays > 0 ? "Trial" : "Active";
        var trialEnds = plan.TrialDays > 0 ? now.AddDays(plan.TrialDays) : (DateTime?)null;

        var sub = new Subscription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = request.CustomerId,
            CustomerName = request.CustomerName,
            CustomerEmail = request.CustomerEmail,
            PlanId = plan.Id,
            PlanName = plan.Name,
            BillingCycle = plan.BillingCycle,
            Price = plan.Price,
            Status = status,
            StartDate = now,
            CurrentPeriodEnd = periodEnd,
            TrialEndsAt = trialEnds,
            CreatedAt = now,
        };
        _db.Subscriptions.Add(sub);
        await _db.SaveChangesAsync(ct);
        return sub.Id;
    }

    public async Task CancelSubscription(Guid id, CancellationToken ct)
    {
        var sub = await _db.Subscriptions.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Subscription not found.");
        sub.Status = "Cancelled";
        sub.CancelledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SubscriptionDto>> GetDueForBilling(DateTime now, CancellationToken ct)
    {
        var rows = await _db.Subscriptions.IgnoreQueryFilters()
            .Where(s => (s.Status == "Active" || s.Status == "Trial") && s.CurrentPeriodEnd <= now)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task AdvanceBillingPeriod(Guid id, CancellationToken ct)
    {
        var sub = await _db.Subscriptions.IgnoreQueryFilters()
            .SingleOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new InvalidOperationException("Subscription not found.");
        sub.CurrentPeriodEnd = sub.BillingCycle switch
        {
            "Monthly" => sub.CurrentPeriodEnd.AddMonths(1),
            "Quarterly" => sub.CurrentPeriodEnd.AddMonths(3),
            "Annual" => sub.CurrentPeriodEnd.AddYears(1),
            _ => sub.CurrentPeriodEnd.AddMonths(1)
        };
        if (sub.Status == "Trial") sub.Status = "Active";
        await _db.SaveChangesAsync(ct);
    }

    private static SubscriptionPlanDto ToDto(SubscriptionPlan p) => new(
        p.Id, p.Name, p.Description, p.BillingCycle, p.Price, p.TrialDays, p.IsActive, p.CreatedAt);

    private static SubscriptionDto ToDto(Subscription s) => new(
        s.Id, s.CustomerId, s.CustomerName, s.CustomerEmail, s.PlanId, s.PlanName,
        s.BillingCycle, s.Price, s.Status, s.StartDate, s.CurrentPeriodEnd,
        s.TrialEndsAt, s.CancelledAt, s.CreatedAt);
}
