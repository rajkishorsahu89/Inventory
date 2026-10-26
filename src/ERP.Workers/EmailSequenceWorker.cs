using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Infrastructure.Persistence;
using ERP.Platform.Email;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

// Runs hourly. For each active enrollment, checks whether the next sequence
// step is due (EnrolledAt + step.DayOffset <= now) and — if so — sends the
// step email, advances CurrentStepIndex, and marks the enrollment Completed
// once all steps have been sent.
//
// Leads and Contacts both carry an Email field, so a single cross-entity lookup
// is enough to resolve the recipient address. No SMTP configuration means the
// email is handled by whichever IEmailSender is registered (Azure, SMTP, or the
// dev LoggingEmailSender that writes to the console).
public class EmailSequenceWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailSequenceWorker> _logger;

    public EmailSequenceWorker(IServiceScopeFactory scopeFactory, ILogger<EmailSequenceWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Stagger startup so the worker doesn't pile on with others.
        await Task.Delay(TimeSpan.FromSeconds(90), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "EmailSequenceWorker run failed; will retry in 1 h.");
            }
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        // Phase 1 — cross-tenant worklist (bypass query filter to see all tenants).
        List<(Guid EnrollmentId, Guid TenantId)> worklist;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<CrmDbContext>();
            worklist = await db.SequenceEnrollments
                .IgnoreQueryFilters()
                .Where(e => e.Status == "Active")
                .Select(e => new { e.Id, e.TenantId })
                .ToListAsync(ct)
                .ContinueWith(r => r.Result.Select(x => (x.Id, x.TenantId)).ToList(), ct);
        }

        _logger.LogInformation("EmailSequenceWorker: {Count} active enrollment(s) to check.", worklist.Count);

        // Phase 2 — per-enrollment scoped execution.
        foreach (var (enrollmentId, tenantId) in worklist)
        {
            using var scope = _scopeFactory.CreateScope();
            var workerCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            workerCtx.TenantId = tenantId;

            var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
            var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

            try
            {
                var enrollment = await db.SequenceEnrollments
                    .IgnoreQueryFilters()
                    .SingleOrDefaultAsync(e => e.Id == enrollmentId, ct);

                if (enrollment is null || enrollment.Status != "Active") continue;

                var sequence = await db.EmailSequences
                    .IgnoreQueryFilters()
                    .Include(s => s.Steps)
                    .SingleOrDefaultAsync(s => s.Id == enrollment.SequenceId, ct);

                if (sequence is null || !sequence.IsActive) continue;

                var steps = sequence.Steps.OrderBy(s => s.DayOffset).ToList();
                if (enrollment.CurrentStepIndex >= steps.Count) continue;

                var step = steps[enrollment.CurrentStepIndex];
                var sendAt = enrollment.EnrolledAt.AddDays(step.DayOffset);
                if (now < sendAt) continue;

                // Resolve recipient email from Lead or Contact.
                string? toEmail = enrollment.ContactType == "Lead"
                    ? await db.Leads.IgnoreQueryFilters()
                        .Where(l => l.Id == enrollment.ContactId)
                        .Select(l => (string?)l.Email)
                        .SingleOrDefaultAsync(ct)
                    : await db.Contacts.IgnoreQueryFilters()
                        .Where(c => c.Id == enrollment.ContactId)
                        .Select(c => (string?)c.Email)
                        .SingleOrDefaultAsync(ct);

                if (string.IsNullOrWhiteSpace(toEmail))
                {
                    _logger.LogWarning(
                        "EmailSequenceWorker: enrollment {EnrollmentId} has no resolvable email; skipping.",
                        enrollmentId);
                    continue;
                }

                await emailSender.SendAsync(
                    toEmail,
                    step.Subject,
                    step.Body,
                    ct,
                    context: $"crm.sequence.step:{step.Id}");

                enrollment.AdvanceStep(steps.Count);
                await db.SaveChangesAsync(ct);

                _logger.LogInformation(
                    "EmailSequenceWorker: sent step {StepIndex} of sequence {SequenceId} to {Email} (enrollment {EnrollmentId}).",
                    enrollment.CurrentStepIndex - 1, sequence.Id, toEmail, enrollmentId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex,
                    "EmailSequenceWorker: failed for enrollment {EnrollmentId} (tenant {TenantId}).",
                    enrollmentId, tenantId);
            }
        }
    }
}
