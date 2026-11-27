using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Marketing;

public enum ConsentState { Unknown, OptedIn, OptedOut }

public class MarketingContactConsent : Entity
{
    public Guid? ContactId { get; private set; }
    public string Phone { get; private set; } = null!;
    public string ContactName { get; private set; } = null!;
    public ConsentState WhatsApp { get; private set; }
    public ConsentState Email { get; private set; }
    public ConsentState Sms { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private MarketingContactConsent() { }

    public static MarketingContactConsent Create(Guid tenantId, Guid? contactId, string phone, string contactName)
    {
        return new MarketingContactConsent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ContactId = contactId,
            Phone = phone,
            ContactName = contactName,
            WhatsApp = ConsentState.Unknown,
            Email = ConsentState.Unknown,
            Sms = ConsentState.Unknown,
            UpdatedAt = DateTime.UtcNow,
        };
    }

    public void SetWhatsApp(ConsentState state) { WhatsApp = state; UpdatedAt = DateTime.UtcNow; }
    public void SetEmail(ConsentState state) { Email = state; UpdatedAt = DateTime.UtcNow; }
    public void SetSms(ConsentState state) { Sms = state; UpdatedAt = DateTime.UtcNow; }
}
