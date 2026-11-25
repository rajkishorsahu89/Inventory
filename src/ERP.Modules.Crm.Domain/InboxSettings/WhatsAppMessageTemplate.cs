using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.InboxSettings;

public class WhatsAppMessageTemplate : Entity
{
    public string Channel { get; private set; } = "WhatsApp";
    public string Name { get; private set; } = null!;
    public string Language { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public string BodyText { get; private set; } = null!;
    public bool IsActive { get; private set; }

    // Meta sync fields
    public string? MetaTemplateId { get; private set; }
    public string? ButtonsJson { get; private set; }
    public DateTime? LastSyncedAt { get; private set; }

    private WhatsAppMessageTemplate() { }

    public static WhatsAppMessageTemplate Create(
        Guid tenantId, string channel, string name, string language, string category, string bodyText)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Channel = channel.Trim(),
            Name = name.Trim(),
            Language = language.Trim(),
            Category = category.Trim(),
            BodyText = bodyText.Trim(),
            IsActive = true,
        };

    public void Update(string name, string language, string category, string bodyText, bool isActive)
    {
        Name = name.Trim();
        Language = language.Trim();
        Category = category.Trim();
        BodyText = bodyText.Trim();
        IsActive = isActive;
    }

    public void SyncFromMeta(string metaId, string name, string language, string category, string bodyText, string? buttonsJson)
    {
        MetaTemplateId = metaId;
        Name = name.Trim();
        Language = language.Trim();
        Category = category.Trim();
        BodyText = bodyText.Trim();
        ButtonsJson = buttonsJson;
        IsActive = true;
        LastSyncedAt = DateTime.UtcNow;
    }
}
