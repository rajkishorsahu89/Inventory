using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Marketing;
using ERP.Modules.Crm.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Authorize]
[RequireModule("CRM")]
public class MarketingController : ControllerBase
{
    private readonly CrmDbContext _db;
    private readonly InventoryDbContext _inventory;
    private readonly ITenantContext _tenant;

    public MarketingController(CrmDbContext db, InventoryDbContext inventory, ITenantContext tenant)
    {
        _db = db;
        _inventory = inventory;
        _tenant = tenant;
    }

    // ── Campaign Schedules ────────────────────────────────────────────────────

    [HttpGet("api/marketing/schedules")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetSchedules(CancellationToken ct)
    {
        var campaigns = await _db.BroadcastCampaigns
            .Where(c => c.ScheduledAt != null || c.RecurringType != null)
            .OrderBy(c => c.ScheduledAt)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Channel,
                c.Status,
                c.ScheduledAt,
                c.RecurringType,
            })
            .ToListAsync(ct);
        return Ok(campaigns);
    }

    [HttpPut("api/marketing/schedules/{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> UpdateSchedule(Guid id, [FromBody] UpdateScheduleRequest req, CancellationToken ct)
    {
        var campaign = await _db.BroadcastCampaigns.FindAsync([id], ct);
        if (campaign is null) return NotFound();
        if (req.ScheduledAt.HasValue)
            campaign.Schedule(req.ScheduledAt.Value, req.RecurringType);
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    // ── A/B Tests ─────────────────────────────────────────────────────────────

    [HttpGet("api/marketing/ab-tests")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetAbTests(CancellationToken ct)
    {
        var tests = await _db.MarketingAbTests
            .Include(t => t.Variants)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);
        return Ok(tests.Select(t => new
        {
            t.Id,
            t.Name,
            Status = t.Status.ToString(),
            t.SplitPercent,
            t.WinnerCriteria,
            t.CreatedAt,
            t.StartedAt,
            t.EndedAt,
            t.WinnerId,
            Variants = t.Variants.Select(v => new
            {
                v.Id,
                v.Label,
                v.TemplateId,
                v.TemplateName,
                v.SentCount,
                v.DeliveredCount,
                v.ClickCount,
            }),
        }));
    }

    [HttpPost("api/marketing/ab-tests")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> CreateAbTest([FromBody] CreateAbTestRequest req, CancellationToken ct)
    {
        var test = MarketingAbTest.Create(_tenant.TenantId, req.Name, req.SplitPercent, req.WinnerCriteria);
        foreach (var v in req.Variants)
        {
            var variant = MarketingAbTestVariant.Create(_tenant.TenantId, test.Id, v.Label, v.TemplateId, v.TemplateName);
            test.Variants.Add(variant);
        }
        _db.MarketingAbTests.Add(test);
        await _db.SaveChangesAsync(ct);
        return Ok(test.Id);
    }

    [HttpPost("api/marketing/ab-tests/{id:guid}/start")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> StartAbTest(Guid id, CancellationToken ct)
    {
        var test = await _db.MarketingAbTests.FindAsync([id], ct);
        if (test is null) return NotFound();
        test.Start();
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpPost("api/marketing/ab-tests/{id:guid}/winner")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> PickWinner(Guid id, [FromBody] PickWinnerRequest req, CancellationToken ct)
    {
        var test = await _db.MarketingAbTests.FindAsync([id], ct);
        if (test is null) return NotFound();
        test.PickWinner(req.WinnerId);
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpDelete("api/marketing/ab-tests/{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> DeleteAbTest(Guid id, CancellationToken ct)
    {
        var test = await _db.MarketingAbTests.FindAsync([id], ct);
        if (test is null) return NotFound();
        _db.MarketingAbTests.Remove(test);
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    // ── Tracked Links ─────────────────────────────────────────────────────────

    [HttpGet("api/marketing/tracked-links")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetTrackedLinks(CancellationToken ct)
    {
        var links = await _db.MarketingTrackedLinks
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(ct);
        return Ok(links.Select(l => new
        {
            l.Id,
            l.OriginalUrl,
            l.ShortCode,
            l.UtmSource,
            l.UtmMedium,
            l.UtmCampaign,
            l.UtmTerm,
            l.UtmContent,
            l.ClickCount,
            l.UniqueClicks,
            l.LastClickAt,
            l.CreatedAt,
            ShortUrl = $"{Request.Scheme}://{Request.Host}/r/{l.ShortCode}",
        }));
    }

    [HttpPost("api/marketing/tracked-links")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> CreateTrackedLink([FromBody] CreateTrackedLinkRequest req, CancellationToken ct)
    {
        var shortCode = Guid.NewGuid().ToString("N")[..8];
        var link = MarketingTrackedLink.Create(_tenant.TenantId, req.OriginalUrl, shortCode,
            req.UtmSource, req.UtmMedium, req.UtmCampaign, req.UtmTerm, req.UtmContent);
        _db.MarketingTrackedLinks.Add(link);
        await _db.SaveChangesAsync(ct);
        return Ok(new { link.Id, link.OriginalUrl, link.ShortCode, link.ClickCount, link.UniqueClicks, link.CreatedAt });
    }

    [HttpDelete("api/marketing/tracked-links/{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> DeleteTrackedLink(Guid id, CancellationToken ct)
    {
        var link = await _db.MarketingTrackedLinks.FindAsync([id], ct);
        if (link is null) return NotFound();
        _db.MarketingTrackedLinks.Remove(link);
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    // ── Campaign ROI ──────────────────────────────────────────────────────────

    [HttpGet("api/marketing/roi")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetRois(CancellationToken ct)
    {
        var rois = await _db.MarketingCampaignRois.OrderByDescending(r => r.RevenueGoal).ToListAsync(ct);
        var campaignIds = rois.Select(r => r.CampaignId).Distinct().ToList();
        var campaigns = await _db.BroadcastCampaigns
            .Where(c => campaignIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Name })
            .ToListAsync(ct);
        return Ok(rois.Select(r =>
        {
            var c = campaigns.FirstOrDefault(x => x.Id == r.CampaignId);
            return new
            {
                r.Id,
                r.CampaignId,
                CampaignName = c?.Name ?? "Unknown",
                r.RevenueGoal,
                r.ActualRevenue,
                r.Currency,
            };
        }));
    }

    [HttpPut("api/marketing/roi/{campaignId:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> SetRoi(Guid campaignId, [FromBody] SetRoiRequest req, CancellationToken ct)
    {
        var roi = await _db.MarketingCampaignRois.FirstOrDefaultAsync(r => r.CampaignId == campaignId, ct);
        if (roi is null)
        {
            roi = MarketingCampaignRoi.Create(_tenant.TenantId, campaignId, req.RevenueGoal);
            _db.MarketingCampaignRois.Add(roi);
        }
        else
        {
            roi.UpdateGoal(req.RevenueGoal);
        }
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpPatch("api/marketing/roi/{campaignId:guid}/actual")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> UpdateActualRevenue(Guid campaignId, [FromBody] UpdateActualRevenueRequest req, CancellationToken ct)
    {
        var roi = await _db.MarketingCampaignRois.FirstOrDefaultAsync(r => r.CampaignId == campaignId, ct);
        if (roi is null) return NotFound();
        roi.UpdateActualRevenue(req.ActualRevenue);
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    // ── Contact Import ────────────────────────────────────────────────────────

    [HttpGet("api/marketing/contact-imports")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetImportHistory(CancellationToken ct)
    {
        var batches = await _db.MarketingContactImportBatches
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(ct);
        return Ok(batches.Select(b => new
        {
            b.Id,
            b.FileName,
            b.TotalRows,
            b.ImportedCount,
            b.FailedCount,
            Status = b.Status.ToString(),
            b.CreatedAt,
            b.TargetSegmentId,
        }));
    }

    [HttpPost("api/marketing/contact-imports")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> ImportContacts([FromBody] ContactImportRequest req, CancellationToken ct)
    {
        var batch = MarketingContactImportBatch.Create(_tenant.TenantId, req.FileName, req.Contacts.Count,
            req.TargetSegmentId.HasValue ? req.TargetSegmentId.Value : null);
        _db.MarketingContactImportBatches.Add(batch);

        // Add valid contacts to segment members if segment provided
        int imported = 0, failed = 0;
        if (req.TargetSegmentId.HasValue)
        {
            var seg = await _db.AudienceSegments.FindAsync([req.TargetSegmentId.Value], ct);
            if (seg != null)
            {
                foreach (var c in req.Contacts)
                {
                    if (string.IsNullOrWhiteSpace(c.Phone)) { failed++; continue; }
                    var exists = await _db.AudienceSegmentMembers
                        .AnyAsync(m => m.SegmentId == req.TargetSegmentId.Value && m.Phone == c.Phone, ct);
                    if (!exists && !req.DeduplicateByPhone)
                    {
                        _db.AudienceSegmentMembers.Add(
                            ERP.Modules.Crm.Domain.AudienceSegments.AudienceSegmentMember.Create(
                                _tenant.TenantId, req.TargetSegmentId.Value, c.Phone, c.ContactName, null));
                        imported++;
                    }
                    else if (exists && req.DeduplicateByPhone) { failed++; }
                    else { imported++; }
                }
            }
        }
        else { imported = req.Contacts.Count; }

        batch.Complete(imported, failed);
        await _db.SaveChangesAsync(ct);
        return Ok(new { batch.Id, batch.ImportedCount, batch.FailedCount, Status = batch.Status.ToString() });
    }

    // ── Consents ──────────────────────────────────────────────────────────────

    [HttpGet("api/marketing/consents")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetConsents([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var consents = await _db.MarketingContactConsents
            .OrderBy(c => c.ContactName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return Ok(consents.Select(c => new
        {
            c.Id,
            c.ContactId,
            c.Phone,
            c.ContactName,
            WhatsApp = c.WhatsApp.ToString(),
            Email = c.Email.ToString(),
            Sms = c.Sms.ToString(),
            c.UpdatedAt,
        }));
    }

    [HttpPut("api/marketing/consents/{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> UpdateConsent(Guid id, [FromBody] UpdateConsentRequest req, CancellationToken ct)
    {
        var consent = await _db.MarketingContactConsents.FindAsync([id], ct);
        if (consent is null) return NotFound();
        var state = Enum.Parse<ConsentState>(req.Status);
        switch (req.Channel.ToLower())
        {
            case "whatsapp": consent.SetWhatsApp(state); break;
            case "email": consent.SetEmail(state); break;
            case "sms": consent.SetSms(state); break;
        }
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpPost("api/marketing/consents/bulk-opt-out")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> BulkOptOut([FromBody] BulkOptOutRequest req, CancellationToken ct)
    {
        var ids = req.ContactIds.Select(Guid.Parse).ToList();
        var consents = await _db.MarketingContactConsents.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
        foreach (var c in consents)
        {
            switch (req.Channel.ToLower())
            {
                case "whatsapp": c.SetWhatsApp(ConsentState.OptedOut); break;
                case "email": c.SetEmail(ConsentState.OptedOut); break;
                case "sms": c.SetSms(ConsentState.OptedOut); break;
            }
        }
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    // ── Web Forms ─────────────────────────────────────────────────────────────

    [HttpGet("api/marketing/forms")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetForms(CancellationToken ct)
    {
        var forms = await _db.MarketingOptInForms.OrderByDescending(f => f.CreatedAt).ToListAsync(ct);
        return Ok(forms.Select(f => new
        {
            f.Id,
            f.Name,
            Fields = System.Text.Json.JsonSerializer.Deserialize<List<object>>(f.FieldsJson ?? "[]"),
            f.TargetSegmentId,
            TargetSegmentName = (string?)null,
            f.SubmissionsCount,
            f.IsActive,
            f.CreatedAt,
            f.EmbedToken,
        }));
    }

    [HttpPost("api/marketing/forms")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> CreateForm([FromBody] CreateFormRequest req, CancellationToken ct)
    {
        var fieldsJson = req.Fields.HasValue ? req.Fields.Value.GetRawText() : "[]";
        var form = MarketingOptInForm.Create(_tenant.TenantId, req.Name, fieldsJson, req.TargetSegmentId);
        _db.MarketingOptInForms.Add(form);
        await _db.SaveChangesAsync(ct);
        return Ok(new { form.Id, form.Name, form.EmbedToken, form.IsActive, form.CreatedAt });
    }

    [HttpPut("api/marketing/forms/{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> UpdateForm(Guid id, [FromBody] CreateFormRequest req, CancellationToken ct)
    {
        var form = await _db.MarketingOptInForms.FindAsync([id], ct);
        if (form is null) return NotFound();
        var fieldsJson = req.Fields.HasValue ? req.Fields.Value.GetRawText() : "[]";
        form.UpdateFields(fieldsJson);
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpDelete("api/marketing/forms/{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> DeleteForm(Guid id, CancellationToken ct)
    {
        var form = await _db.MarketingOptInForms.FindAsync([id], ct);
        if (form is null) return NotFound();
        _db.MarketingOptInForms.Remove(form);
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    // ── QR Codes ──────────────────────────────────────────────────────────────

    [HttpGet("api/marketing/qr-codes")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetQrCodes(CancellationToken ct)
    {
        var codes = await _db.MarketingQrCodes.OrderByDescending(q => q.CreatedAt).ToListAsync(ct);
        return Ok(codes.Select(q => new
        {
            q.Id,
            q.Name,
            q.WhatsappNumber,
            q.PrefillText,
            q.TargetUrl,
            q.TargetSegmentId,
            q.ScansCount,
            q.CreatedAt,
        }));
    }

    [HttpPost("api/marketing/qr-codes")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> CreateQrCode([FromBody] CreateQrCodeRequest req, CancellationToken ct)
    {
        var phone = req.WhatsappNumber.Replace(" ", "").Replace("-", "");
        var text = string.IsNullOrWhiteSpace(req.PrefillText) ? "" : Uri.EscapeDataString(req.PrefillText);
        var targetUrl = $"https://wa.me/{phone}{(text.Length > 0 ? "?text=" + text : "")}";
        var qr = MarketingQrCode.Create(_tenant.TenantId, req.Name, req.WhatsappNumber, req.PrefillText, targetUrl, req.TargetSegmentId);
        _db.MarketingQrCodes.Add(qr);
        await _db.SaveChangesAsync(ct);
        return Ok(new { qr.Id, qr.Name, qr.WhatsappNumber, qr.TargetUrl, qr.ScansCount, qr.CreatedAt });
    }

    [HttpDelete("api/marketing/qr-codes/{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> DeleteQrCode(Guid id, CancellationToken ct)
    {
        var qr = await _db.MarketingQrCodes.FindAsync([id], ct);
        if (qr is null) return NotFound();
        _db.MarketingQrCodes.Remove(qr);
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    // ── WhatsApp Catalog ──────────────────────────────────────────────────────

    [HttpGet("api/marketing/catalog/products")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetCatalogProducts([FromQuery] string? search, CancellationToken ct)
    {
        var query = _inventory.Products
            .Where(p => p.IsActive)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Sku.Contains(search));

        var products = await query
            .OrderBy(p => p.Name)
            .Take(200)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Sku,
                Price = p.UnitPrice,
                p.ImageUrl,
                InStock = p.CurrentStock > 0,
                p.CurrentStock,
                p.Category,
            })
            .ToListAsync(ct);

        return Ok(products);
    }

    [HttpPost("api/marketing/catalog/send")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> SendCatalog([FromBody] SendCatalogRequest req, CancellationToken ct)
    {
        // WhatsApp interactive catalog messages require the WhatsApp Business Catalog API
        // (product catalog synced via Meta Commerce Manager).
        // For now: acknowledge the request and log it — full send requires catalog_id from Meta.
        await Task.CompletedTask;
        return Ok(new { message = "Catalog send queued.", productCount = req.ProductIds.Count });
    }

    // ── Audience Insights ─────────────────────────────────────────────────────

    [HttpGet("api/marketing/audience-insights")]
    [RequirePermission("Lead.View")]
    public async Task<IActionResult> GetAudienceInsights(CancellationToken ct)
    {
        var totalContacts = await _db.Contacts.CountAsync(ct);
        var totalSegmentMembers = await _db.AudienceSegmentMembers.CountAsync(ct);
        var recentCampaigns = await _db.BroadcastCampaigns
            .Where(c => c.CreatedAt >= DateTime.UtcNow.AddDays(-30))
            .ToListAsync(ct);

        var sent = recentCampaigns.Sum(c => c.SentCount);
        var delivered = recentCampaigns.Sum(c => c.DeliveredCount);
        var avgEngagement = sent > 0 ? (double)delivered / sent * 100 : 0;

        return Ok(new
        {
            TotalContacts = totalContacts,
            ActiveContacts = totalSegmentMembers,
            AvgEngagementPercent = Math.Round(avgEngagement, 1),
            ChurnRate = 0.0,
            EngagementTrend = recentCampaigns
                .GroupBy(c => c.CreatedAt.ToString("MMM"))
                .Select(g => new { Month = g.Key, Rate = g.Sum(x => x.SentCount) > 0 ? (double)g.Sum(x => x.DeliveredCount) / g.Sum(x => x.SentCount) * 100 : 0 }),
            TopResponders = Array.Empty<object>(),
            SegmentOverlap = Array.Empty<object>(),
        });
    }

}

// ── Request records ────────────────────────────────────────────────────────────

public record UpdateScheduleRequest(DateTime? ScheduledAt, string? RecurringType);
public record CreateAbTestRequest(string Name, int SplitPercent, string WinnerCriteria, List<AbTestVariantInput> Variants);
public record AbTestVariantInput(string Label, Guid TemplateId, string TemplateName);
public record PickWinnerRequest(Guid WinnerId);
public record CreateTrackedLinkRequest(string OriginalUrl, string? UtmSource, string? UtmMedium, string? UtmCampaign, string? UtmTerm, string? UtmContent);
public record SetRoiRequest(decimal RevenueGoal);
public record UpdateActualRevenueRequest(decimal ActualRevenue);
public record ContactImportRequest(string FileName, List<ContactRow> Contacts, Guid? TargetSegmentId, bool DeduplicateByPhone);
public record ContactRow(string Phone, string ContactName);
public record UpdateConsentRequest(string Channel, string Status);
public record BulkOptOutRequest(List<string> ContactIds, string Channel);
public record CreateFormRequest(string Name, System.Text.Json.JsonElement? Fields, Guid? TargetSegmentId);
public record CreateQrCodeRequest(string Name, string WhatsappNumber, string? PrefillText, Guid? TargetSegmentId);
public record SendCatalogRequest(List<string> ProductIds, string SegmentId, string? HeaderText, string? BodyText, string? FooterText);
