using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Subscriptions;

// §3.7 of the architecture plan. Only the states this increment actually drives are
// implemented: StartTrial (signup) and Expire (TrialExpiryWorker). Convert/Cancel/
// PastDue transitions belong to the deferred Billing piece (§3.8) — adding them now,
// with nothing to call them, would be speculative code with no caller.
public class OrganisationSubscription
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string PlanCode { get; private set; } = null!;
    public SubscriptionStatus Status { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime? TrialEndsAt { get; private set; }
    public DateTime? ConvertedAt { get; private set; }

    private OrganisationSubscription()
    {
        // EF Core
    }

    public static OrganisationSubscription StartTrial(Guid organisationId, string planCode, int trialDays)
        => new()
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            PlanCode = planCode,
            Status = SubscriptionStatus.Trial,
            StartDate = DateTime.UtcNow,
            TrialEndsAt = DateTime.UtcNow.AddDays(trialDays)
        };

    public void Expire()
    {
        if (Status != SubscriptionStatus.Trial)
            throw new DomainException($"Cannot expire a subscription in '{Status}' status.");

        Status = SubscriptionStatus.Expired;
    }

    public void ExtendTrial(int additionalDays)
    {
        if (Status != SubscriptionStatus.Trial)
            throw new DomainException($"Cannot extend a trial that is in '{Status}' status.");

        TrialEndsAt = (TrialEndsAt ?? DateTime.UtcNow).AddDays(additionalDays);
    }
}
