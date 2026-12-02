using ERP.Modules.Subscriptions.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Subscriptions.Infrastructure.Persistence;

public class SubscriptionsService : ISubscriptionsService
{
    private readonly SubscriptionsDbContext _db;
    private readonly IPaymentGatewayService _gateway;

    public SubscriptionsService(SubscriptionsDbContext db, IPaymentGatewayService gateway)
    {
        _db = db;
        _gateway = gateway;
    }

    // ── Plans ─────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetPlans(CancellationToken ct)
        => (await _db.Plans.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct)).Select(ToDto).ToList();

    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansByTenant(Guid tenantId, CancellationToken ct)
        => (await _db.Plans.IgnoreQueryFilters().AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.IsActive)
            .OrderBy(p => p.Price).ToListAsync(ct)).Select(ToDto).ToList();

    public async Task<Guid> CreatePlan(Guid tenantId, CreatePlanRequest request, CancellationToken ct)
    {
        var plan = new SubscriptionPlan
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            Name = request.Name, Description = request.Description,
            BillingCycle = request.BillingCycle, Price = request.Price,
            TrialDays = request.TrialDays, IsActive = true, CreatedAt = DateTime.UtcNow,
        };
        _db.Plans.Add(plan);
        await _db.SaveChangesAsync(ct);
        return plan.Id;
    }

    public async Task UpdatePlan(Guid id, UpdatePlanRequest request, CancellationToken ct)
    {
        var plan = await _db.Plans.FindAsync([id], ct) ?? throw new InvalidOperationException("Plan not found.");
        plan.Name = request.Name; plan.Description = request.Description;
        plan.BillingCycle = request.BillingCycle; plan.Price = request.Price; plan.TrialDays = request.TrialDays;
        await _db.SaveChangesAsync(ct);
    }

    public async Task TogglePlan(Guid id, CancellationToken ct)
    {
        var plan = await _db.Plans.FindAsync([id], ct) ?? throw new InvalidOperationException("Plan not found.");
        plan.IsActive = !plan.IsActive;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeletePlan(Guid id, CancellationToken ct)
    {
        var plan = await _db.Plans.FindAsync([id], ct) ?? throw new InvalidOperationException("Plan not found.");
        _db.Plans.Remove(plan);
        await _db.SaveChangesAsync(ct);
    }

    // ── Subscriptions ─────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SubscriptionDto>> GetSubscriptions(CancellationToken ct)
        => (await _db.Subscriptions.AsNoTracking().OrderByDescending(s => s.CreatedAt).ToListAsync(ct)).Select(ToDto).ToList();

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
        var periodEnd = plan.BillingCycle switch
        {
            "Monthly" => now.AddMonths(1), "Quarterly" => now.AddMonths(3),
            "Annual" => now.AddYears(1), _ => now.AddMonths(1)
        };
        var status = plan.TrialDays > 0 ? "Trial" : "Active";
        var sub = new Subscription
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            CustomerId = request.CustomerId, CustomerName = request.CustomerName,
            CustomerEmail = request.CustomerEmail, PlanId = plan.Id, PlanName = plan.Name,
            BillingCycle = plan.BillingCycle, Price = plan.Price, Status = status,
            StartDate = now, CurrentPeriodEnd = periodEnd,
            TrialEndsAt = plan.TrialDays > 0 ? now.AddDays(plan.TrialDays) : null,
            CreatedAt = now,
            SelfServiceToken = Guid.NewGuid().ToString("N"),
        };
        _db.Subscriptions.Add(sub);
        _db.History.Add(new SubscriptionHistoryEntry
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = sub.Id,
            Event = status == "Trial" ? "TrialStarted" : "Created",
            Description = $"Subscribed to {plan.Name} ({plan.BillingCycle})",
            CreatedAt = now,
        });
        await _db.SaveChangesAsync(ct);
        return sub.Id;
    }

    public async Task CancelSubscription(Guid id, CancellationToken ct)
    {
        var sub = await _db.Subscriptions.FindAsync([id], ct) ?? throw new InvalidOperationException("Subscription not found.");
        sub.Status = "Cancelled"; sub.CancelledAt = DateTime.UtcNow;
        _db.History.Add(new SubscriptionHistoryEntry
        {
            Id = Guid.NewGuid(), TenantId = sub.TenantId, SubscriptionId = sub.Id,
            Event = "Cancelled", CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task PauseSubscription(Guid id, CancellationToken ct)
    {
        var sub = await _db.Subscriptions.FindAsync([id], ct) ?? throw new InvalidOperationException("Subscription not found.");
        sub.Status = "Paused";
        _db.History.Add(new SubscriptionHistoryEntry
        {
            Id = Guid.NewGuid(), TenantId = sub.TenantId, SubscriptionId = sub.Id,
            Event = "Paused", CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task ResumeSubscription(Guid id, CancellationToken ct)
    {
        var sub = await _db.Subscriptions.FindAsync([id], ct) ?? throw new InvalidOperationException("Subscription not found.");
        sub.Status = "Active";
        _db.History.Add(new SubscriptionHistoryEntry
        {
            Id = Guid.NewGuid(), TenantId = sub.TenantId, SubscriptionId = sub.Id,
            Event = "Resumed", CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task ChangePlan(Guid id, Guid tenantId, ChangePlanRequest request, CancellationToken ct)
    {
        var sub = await _db.Subscriptions.FindAsync([id], ct) ?? throw new InvalidOperationException("Subscription not found.");
        var newPlan = await _db.Plans.SingleOrDefaultAsync(p => p.Id == request.NewPlanId, ct)
            ?? throw new InvalidOperationException("New plan not found.");

        var now = DateTime.UtcNow;
        decimal prorationCredit = 0;
        decimal prorationCharge = 0;

        if (request.Effective == "Immediate")
        {
            var totalDays = (sub.CurrentPeriodEnd - sub.StartDate).TotalDays;
            var remainingDays = (sub.CurrentPeriodEnd - now).TotalDays;
            if (totalDays > 0 && remainingDays > 0)
            {
                prorationCredit = sub.Price * (decimal)(remainingDays / totalDays);
                prorationCharge = newPlan.Price * (decimal)(remainingDays / totalDays);
            }

            var oldPlanName = sub.PlanName;
            sub.PreviousPlanId = sub.PlanId;
            sub.PreviousPlanName = sub.PlanName;
            sub.PlanChangedAt = now;
            sub.PlanId = newPlan.Id;
            sub.PlanName = newPlan.Name;
            sub.BillingCycle = newPlan.BillingCycle;
            sub.Price = newPlan.Price;

            var netCharge = prorationCharge - prorationCredit;
            if (netCharge > 0)
            {
                _db.Payments.Add(new SubscriptionPayment
                {
                    Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = sub.Id,
                    Amount = Math.Round(netCharge, 2),
                    BillingPeriod = now.ToString("yyyy-MM"),
                    Status = "Pending", CreatedAt = now,
                    Notes = $"Proration charge: upgrade from {oldPlanName} to {newPlan.Name}",
                });
            }

            _db.History.Add(new SubscriptionHistoryEntry
            {
                Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = sub.Id,
                Event = "PlanChanged",
                Description = $"Plan changed from {oldPlanName} to {newPlan.Name} (proration credit ₹{prorationCredit:N2}, charge ₹{prorationCharge:N2})",
                CreatedAt = now,
            });
        }
        else
        {
            // NextCycle: schedule the change, record history only
            sub.PreviousPlanId = sub.PlanId;
            sub.PreviousPlanName = sub.PlanName;
            sub.PlanChangedAt = now;
            sub.PlanId = newPlan.Id;
            sub.PlanName = newPlan.Name;
            sub.BillingCycle = newPlan.BillingCycle;
            sub.Price = newPlan.Price;

            _db.History.Add(new SubscriptionHistoryEntry
            {
                Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = sub.Id,
                Event = "PlanChanged",
                Description = $"Plan changed to {newPlan.Name} effective next cycle ({sub.CurrentPeriodEnd:yyyy-MM-dd})",
                CreatedAt = now,
            });
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<SubscriptionDto?> GetSubscriptionByToken(string token, CancellationToken ct)
    {
        var s = await _db.Subscriptions.IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.SelfServiceToken == token, ct);
        return s is null ? null : ToDto(s);
    }

    public async Task RotateSelfServiceToken(Guid id, CancellationToken ct)
    {
        var s = await _db.Subscriptions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) return;
        s.SelfServiceToken = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SubscriptionDto>> GetSubscriptionsByEmail(string email, CancellationToken ct)
    {
        var rows = await _db.Subscriptions.IgnoreQueryFilters().AsNoTracking()
            .Where(s => s.CustomerEmail == email && s.SelfServiceToken != null && s.Status != "Cancelled")
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    // ── History ───────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SubscriptionHistoryEntryDto>> GetHistory(Guid subscriptionId, CancellationToken ct)
        => (await _db.History.AsNoTracking()
            .Where(h => h.SubscriptionId == subscriptionId)
            .OrderByDescending(h => h.CreatedAt).ToListAsync(ct))
            .Select(h => new SubscriptionHistoryEntryDto(h.Id, h.Event, h.Description, h.CreatedBy, h.CreatedAt))
            .ToList();

    public async Task AddHistory(Guid tenantId, Guid subscriptionId, string @event, string? description, string? createdBy, CancellationToken ct)
    {
        _db.History.Add(new SubscriptionHistoryEntry
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = subscriptionId,
            Event = @event, Description = description, CreatedBy = createdBy, CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
    }

    // ── Payments ──────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SubscriptionPaymentDto>> GetPayments(Guid subscriptionId, CancellationToken ct)
        => (await _db.Payments.AsNoTracking()
            .Where(p => p.SubscriptionId == subscriptionId)
            .OrderByDescending(p => p.BillingPeriod).ToListAsync(ct))
            .Select(ToPaymentDto).ToList();

    public async Task RecordPayment(Guid tenantId, Guid subscriptionId, RecordPaymentRequest request, CancellationToken ct)
    {
        // Update existing pending payment for this period if one exists, else create new
        var existing = await _db.Payments
            .FirstOrDefaultAsync(p => p.SubscriptionId == subscriptionId && p.BillingPeriod == request.BillingPeriod, ct);
        if (existing is not null)
        {
            existing.Amount = request.Amount; existing.PaidAt = request.PaidAt;
            existing.Status = "Paid"; existing.Method = request.Method; existing.Notes = request.Notes;
        }
        else
        {
            _db.Payments.Add(new SubscriptionPayment
            {
                Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = subscriptionId,
                Amount = request.Amount, BillingPeriod = request.BillingPeriod,
                PaidAt = request.PaidAt, Status = "Paid",
                Method = request.Method, Notes = request.Notes, CreatedAt = DateTime.UtcNow,
            });
        }
        _db.History.Add(new SubscriptionHistoryEntry
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = subscriptionId,
            Event = "PaymentReceived",
            Description = $"₹{request.Amount:N0} received via {request.Method} for {request.BillingPeriod}",
            CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task CreatePendingPayment(Guid tenantId, Guid subscriptionId, decimal amount, string billingPeriod, CancellationToken ct)
    {
        var alreadyExists = await _db.Payments.AnyAsync(
            p => p.SubscriptionId == subscriptionId && p.BillingPeriod == billingPeriod, ct);
        if (alreadyExists) return;

        _db.Payments.Add(new SubscriptionPayment
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = subscriptionId,
            Amount = amount, BillingPeriod = billingPeriod,
            Status = "Pending", CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
    }

    // ── Dunning ───────────────────────────────────────────────────────────────

    public async Task RetryFailedPayment(Guid paymentId, CancellationToken ct)
    {
        var payment = await _db.Payments.FindAsync([paymentId], ct)
            ?? throw new InvalidOperationException("Payment not found.");
        var sub = await _db.Subscriptions.FindAsync([payment.SubscriptionId], ct)
            ?? throw new InvalidOperationException("Subscription not found.");

        var now = DateTime.UtcNow;
        payment.FailedAttempts++;

        var (success, gatewayId, error) = await _gateway.ChargeAsync(
            sub.CustomerEmail, payment.Amount,
            $"Subscription retry: {sub.PlanName} ({payment.BillingPeriod})", ct);

        _db.DunningLogs.Add(new SubscriptionDunningLog
        {
            Id = Guid.NewGuid(), TenantId = payment.TenantId, PaymentId = paymentId,
            AttemptNumber = payment.FailedAttempts, AttemptedAt = now,
            Status = success ? "Success" : "Failed",
            ErrorMessage = error,
            GatewayProvider = payment.GatewayProvider,
        });

        if (success)
        {
            payment.Status = "Paid";
            payment.PaidAt = now;
            payment.GatewayPaymentId = gatewayId;
            payment.DunningStatus = "Resolved";
            payment.NextRetryAt = null;

            _db.History.Add(new SubscriptionHistoryEntry
            {
                Id = Guid.NewGuid(), TenantId = payment.TenantId, SubscriptionId = sub.Id,
                Event = "PaymentRetrySucceeded",
                Description = $"Dunning retry #{payment.FailedAttempts} succeeded for {payment.BillingPeriod}",
                CreatedAt = now,
            });
        }
        else
        {
            payment.Status = "Failed";
            payment.DunningStatus = payment.FailedAttempts >= 3 ? "MaxAttemptsReached" : "Retrying";
            payment.NextRetryAt = payment.FailedAttempts < 3
                ? now.AddDays(payment.FailedAttempts * 2)
                : null;

            _db.History.Add(new SubscriptionHistoryEntry
            {
                Id = Guid.NewGuid(), TenantId = payment.TenantId, SubscriptionId = sub.Id,
                Event = "PaymentRetryFailed",
                Description = $"Dunning retry #{payment.FailedAttempts} failed for {payment.BillingPeriod}: {error}",
                CreatedAt = now,
            });

            if (payment.FailedAttempts >= 3)
                sub.Status = "PastDue";
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SubscriptionPaymentDto>> GetDunningQueue(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var rows = await _db.Payments.IgnoreQueryFilters()
            .Where(p => p.Status == "Failed" && (p.NextRetryAt == null || p.NextRetryAt <= now))
            .ToListAsync(ct);
        return rows.Select(ToPaymentDto).ToList();
    }

    public async Task<IReadOnlyList<SubscriptionDunningLogDto>> GetDunningLogs(Guid paymentId, CancellationToken ct)
        => (await _db.DunningLogs.AsNoTracking()
            .Where(d => d.PaymentId == paymentId)
            .OrderByDescending(d => d.AttemptedAt).ToListAsync(ct))
            .Select(d => new SubscriptionDunningLogDto(
                d.Id, d.PaymentId, d.AttemptNumber, d.AttemptedAt, d.Status, d.ErrorMessage, d.GatewayProvider))
            .ToList();

    // ── Revenue recognition ───────────────────────────────────────────────────

    public async Task GenerateRevenueEntries(Guid tenantId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var activeSubs = await _db.Subscriptions.IgnoreQueryFilters()
            .Where(s => s.TenantId == tenantId && (s.Status == "Active" || s.Status == "Trial"))
            .ToListAsync(ct);

        foreach (var sub in activeSubs)
        {
            var periodStart = sub.CurrentPeriodEnd - (sub.BillingCycle switch
            {
                "Monthly" => TimeSpan.FromDays(30),
                "Quarterly" => TimeSpan.FromDays(91),
                "Annual" => TimeSpan.FromDays(365),
                _ => TimeSpan.FromDays(30)
            });

            var exists = await _db.RevenueEntries.IgnoreQueryFilters()
                .AnyAsync(r => r.SubscriptionId == sub.Id && r.PeriodStart == periodStart, ct);
            if (exists) continue;

            var totalDays = (sub.CurrentPeriodEnd - periodStart).TotalDays;
            var daysElapsed = (now - periodStart).TotalDays;
            var recognizedFraction = totalDays > 0
                ? Math.Min(1, Math.Max(0, daysElapsed / totalDays))
                : 0;

            var recognized = Math.Round(sub.Price * (decimal)recognizedFraction, 2);
            var deferred = sub.Price - recognized;

            _db.RevenueEntries.Add(new SubscriptionRevenueEntry
            {
                Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = sub.Id,
                PeriodStart = periodStart, PeriodEnd = sub.CurrentPeriodEnd,
                TotalAmount = sub.Price, RecognizedAmount = recognized, DeferredAmount = deferred,
                Status = recognized >= sub.Price ? "FullyRecognized" : "Deferred",
                RecognizedAt = recognized > 0 ? now : null,
                CreatedAt = now,
            });
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SubscriptionRevenueEntryDto>> GetRevenueEntries(Guid subscriptionId, CancellationToken ct)
        => (await _db.RevenueEntries.AsNoTracking()
            .Where(r => r.SubscriptionId == subscriptionId)
            .OrderByDescending(r => r.PeriodStart).ToListAsync(ct))
            .Select(r => new SubscriptionRevenueEntryDto(
                r.Id, r.SubscriptionId, r.PeriodStart, r.PeriodEnd,
                r.TotalAmount, r.RecognizedAmount, r.DeferredAmount,
                r.Status, r.RecognizedAt, r.PostedAt, r.CreatedAt))
            .ToList();

    // ── Billing worker helpers ────────────────────────────────────────────────

    public async Task<IReadOnlyList<SubscriptionDto>> GetDueForBilling(DateTime now, CancellationToken ct)
    {
        var rows = await _db.Subscriptions.IgnoreQueryFilters()
            .Where(s => (s.Status == "Active" || s.Status == "Trial") && s.CurrentPeriodEnd <= now)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task AdvanceBillingPeriod(Guid id, CancellationToken ct)
    {
        var sub = await _db.Subscriptions.IgnoreQueryFilters().SingleOrDefaultAsync(s => s.Id == id, ct)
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

    // ── Mappers ───────────────────────────────────────────────────────────────

    private static SubscriptionPlanDto ToDto(SubscriptionPlan p) =>
        new(p.Id, p.Name, p.Description, p.BillingCycle, p.Price, p.TrialDays, p.IsActive, p.CreatedAt);

    private static SubscriptionDto ToDto(Subscription s) =>
        new(s.Id, s.TenantId, s.CustomerId, s.CustomerName, s.CustomerEmail, s.PlanId, s.PlanName,
            s.BillingCycle, s.Price, s.Status, s.StartDate, s.CurrentPeriodEnd,
            s.TrialEndsAt, s.CancelledAt, s.CreatedAt,
            s.PreviousPlanId, s.PreviousPlanName, s.PlanChangedAt, s.SelfServiceToken);

    private static SubscriptionPaymentDto ToPaymentDto(SubscriptionPayment p) =>
        new(p.Id, p.SubscriptionId, p.Amount, p.BillingPeriod, p.PaidAt, p.Status, p.Method, p.Notes, p.CreatedAt,
            p.FailedAttempts, p.NextRetryAt, p.DunningStatus, p.GatewayPaymentId, p.GatewayProvider);

    // ── Support Tickets ───────────────────────────────────────────────────────

    public async Task<Guid> CreateSupportTicket(Guid tenantId, Guid subscriptionId, CreateSupportTicketRequest request, CancellationToken ct)
    {
        var sub = await _db.Subscriptions.FindAsync([subscriptionId], ct)
            ?? throw new InvalidOperationException("Subscription not found.");
        var ticket = new SubscriptionSupportTicket
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = subscriptionId,
            CustomerName = sub.CustomerName, CustomerEmail = sub.CustomerEmail,
            Subject = request.Subject, Description = request.Description,
            Priority = request.Priority, Status = "Open",
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
        };
        _db.SupportTickets.Add(ticket);
        await _db.SaveChangesAsync(ct);
        return ticket.Id;
    }

    public async Task UpdateSupportTicket(Guid id, CreateSupportTicketRequest request, CancellationToken ct)
    {
        var ticket = await _db.SupportTickets.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Ticket not found.");
        ticket.Subject = request.Subject;
        ticket.Description = request.Description;
        ticket.Priority = request.Priority;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateTicketStatus(Guid id, UpdateTicketStatusRequest request, CancellationToken ct)
    {
        var ticket = await _db.SupportTickets.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Ticket not found.");
        ticket.Status = request.Status;
        if (request.Resolution != null) ticket.Resolution = request.Resolution;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<SubscriptionSupportTicketDto?> GetTicket(Guid ticketId, CancellationToken ct)
    {
        var t = await _db.SupportTickets.AsNoTracking().IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == ticketId, ct);
        return t == null ? null : ToTicketDto(t);
    }

    public async Task<IReadOnlyList<TicketCommentDto>> GetTicketComments(Guid ticketId, CancellationToken ct)
        => (await _db.TicketComments.AsNoTracking().IgnoreQueryFilters()
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.CreatedAt).ToListAsync(ct))
            .Select(c => new TicketCommentDto(c.Id, c.TicketId, c.Body, c.AuthorName, c.AuthorType, c.CreatedAt))
            .ToList();

    public async Task<Guid> AddTicketComment(Guid tenantId, Guid ticketId, AddTicketCommentRequest request, CancellationToken ct)
    {
        var comment = new SubscriptionTicketComment
        {
            Id         = Guid.NewGuid(),
            TenantId   = tenantId,
            TicketId   = ticketId,
            Body       = request.Body,
            AuthorName = request.AuthorName,
            AuthorType = request.AuthorType,
            CreatedAt  = DateTime.UtcNow,
        };
        _db.TicketComments.Add(comment);
        // Mark ticket as InProgress if still Open and a staff comment arrives
        if (request.AuthorType == "Staff")
        {
            var ticket = await _db.SupportTickets.IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == ticketId, ct);
            if (ticket != null && ticket.Status == "Open")
            {
                ticket.Status = "InProgress";
                ticket.UpdatedAt = DateTime.UtcNow;
            }
        }
        await _db.SaveChangesAsync(ct);
        return comment.Id;
    }

    public async Task<IReadOnlyList<SubscriptionSupportTicketDto>> GetSupportTickets(Guid subscriptionId, CancellationToken ct)
        => (await _db.SupportTickets.AsNoTracking().IgnoreQueryFilters()
            .Where(t => t.SubscriptionId == subscriptionId)
            .OrderByDescending(t => t.CreatedAt).ToListAsync(ct))
            .Select(ToTicketDto).ToList();

    public async Task<IReadOnlyList<SubscriptionSupportTicketDto>> GetAllSupportTickets(CancellationToken ct)
        => (await _db.SupportTickets.AsNoTracking()
            .OrderByDescending(t => t.CreatedAt).ToListAsync(ct))
            .Select(ToTicketDto).ToList();

    private static SubscriptionSupportTicketDto ToTicketDto(SubscriptionSupportTicket t) =>
        new(t.Id, t.SubscriptionId, t.CustomerName, t.CustomerEmail,
            t.Subject, t.Description, t.Status, t.Priority, t.Resolution, t.CreatedAt, t.UpdatedAt);
}
