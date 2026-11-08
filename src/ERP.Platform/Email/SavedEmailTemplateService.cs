using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Email;

public class SavedEmailTemplateService : ISavedEmailTemplateService
{
    private readonly PlatformDbContext _db;

    public SavedEmailTemplateService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SavedEmailTemplateDto>> GetAll(Guid tenantId, CancellationToken cancellationToken)
        => await _db.SavedEmailTemplates.AsNoTracking()
            .Where(t => t.TenantId == tenantId)
            .OrderBy(t => t.Name)
            .Select(t => new SavedEmailTemplateDto(t.Id, t.Name, t.Category, t.Subject, t.Body, t.UpdatedAt))
            .ToListAsync(cancellationToken);

    public async Task<Guid> Create(Guid tenantId, string name, string category, string subject, string body, CancellationToken cancellationToken)
    {
        LiquidTemplateRenderer.Validate(subject);
        LiquidTemplateRenderer.Validate(body);

        var template = SavedEmailTemplate.Create(tenantId, name, category, subject, body);
        _db.SavedEmailTemplates.Add(template);
        await _db.SaveChangesAsync(cancellationToken);
        return template.Id;
    }

    public async Task Update(Guid tenantId, Guid id, string name, string category, string subject, string body, CancellationToken cancellationToken)
    {
        LiquidTemplateRenderer.Validate(subject);
        LiquidTemplateRenderer.Validate(body);

        var template = await _db.SavedEmailTemplates.SingleOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId, cancellationToken)
            ?? throw new DomainException("Template not found.");

        template.Update(name, category, subject, body);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var template = await _db.SavedEmailTemplates.SingleOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId, cancellationToken);
        if (template is null) return;

        _db.SavedEmailTemplates.Remove(template);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
