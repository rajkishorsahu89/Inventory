namespace ERP.Platform.Billing;

public class SubscribedAddOn
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string ModuleCode { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTime ActivatedAt { get; private set; }
    public DateTime? DeactivatedAt { get; private set; }
    public string? RazorpaySubscriptionId { get; private set; }

    private SubscribedAddOn() { }

    public static SubscribedAddOn Create(Guid organisationId, string moduleCode, string? razorpaySubscriptionId = null)
        => new()
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            ModuleCode = moduleCode,
            IsActive = true,
            ActivatedAt = DateTime.UtcNow,
            RazorpaySubscriptionId = razorpaySubscriptionId,
        };

    public void Deactivate()
    {
        IsActive = false;
        DeactivatedAt = DateTime.UtcNow;
    }

    public void Reactivate()
    {
        IsActive = true;
        DeactivatedAt = null;
    }
}
