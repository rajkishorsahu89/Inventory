using ERP.Platform.Organisations;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Email;

public class EmailTemplateService : IEmailTemplateService
{
    private readonly PlatformDbContext _db;
    private readonly IOrganisationProfileService _orgProfile;

    public EmailTemplateService(PlatformDbContext db, IOrganisationProfileService orgProfile)
    {
        _db = db;
        _orgProfile = orgProfile;
    }

    public async Task<IReadOnlyList<EmailTemplateDto>> GetAll(Guid tenantId, CancellationToken cancellationToken)
    {
        var overrides = await _db.EmailTemplates.AsNoTracking()
            .Where(t => t.TenantId == tenantId)
            .ToDictionaryAsync(t => t.Code, cancellationToken);

        return EmailTemplateCatalog.Definitions
            .Select(def => overrides.TryGetValue(def.Code, out var over)
                ? new EmailTemplateDto(def.Code, def.Label, over.Subject, over.Body, def.Placeholders, true)
                : new EmailTemplateDto(def.Code, def.Label, def.DefaultSubject, def.DefaultBody, def.Placeholders, false))
            .ToList();
    }

    public async Task Save(Guid tenantId, string code, string subject, string body, CancellationToken cancellationToken)
    {
        EmailTemplateCatalog.Get(code); // throws ArgumentException if code is unknown
        LiquidTemplateRenderer.Validate(subject);
        LiquidTemplateRenderer.Validate(body);

        var existing = await _db.EmailTemplates.SingleOrDefaultAsync(t => t.TenantId == tenantId && t.Code == code, cancellationToken);
        if (existing is null)
            _db.EmailTemplates.Add(EmailTemplate.Create(tenantId, code, subject, body));
        else
            existing.UpdateContent(subject, body);

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task ResetToDefault(Guid tenantId, string code, CancellationToken cancellationToken)
    {
        var existing = await _db.EmailTemplates.SingleOrDefaultAsync(t => t.TenantId == tenantId && t.Code == code, cancellationToken);
        if (existing is null) return;

        _db.EmailTemplates.Remove(existing);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<(string Subject, string Body)> Render(
        Guid tenantId, string code, IReadOnlyDictionary<string, string> placeholders, CancellationToken cancellationToken)
    {
        var definition = EmailTemplateCatalog.Get(code);
        var over = await _db.EmailTemplates.AsNoTracking()
            .SingleOrDefaultAsync(t => t.TenantId == tenantId && t.Code == code, cancellationToken);

        var subject = over?.Subject ?? definition.DefaultSubject;
        var body = over?.Body ?? definition.DefaultBody;

        var orgProfile = await _orgProfile.Get(tenantId, cancellationToken);
        var orgName = orgProfile?.Name ?? "StackKit Labs | ERP Platform";

        var senderName = await _db.EmailAccounts.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.IsDefaultOutgoing)
            .Select(a => a.FromDisplayName)
            .FirstOrDefaultAsync(cancellationToken) ?? orgName;

        var allPlaceholders = new Dictionary<string, string>(placeholders);
        allPlaceholders["SenderName"] = senderName;
        if (!allPlaceholders.ContainsKey("CompanyName"))
            allPlaceholders["CompanyName"] = orgName;
        if (!allPlaceholders.ContainsKey("OrgLogoUrl"))
            allPlaceholders["OrgLogoUrl"] = orgProfile?.LogoUrl ?? "";

        return (LiquidTemplateRenderer.Render(subject, allPlaceholders), LiquidTemplateRenderer.Render(body, allPlaceholders));
    }
}
