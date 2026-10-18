using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Subscriptions;

// §3.7 of the architecture plan. StartTrial (signup) and Expire (TrialExpiryWorker)
// drive the automatic transitions; Activate/Suspend/Cancel are the manual ones a
// platform staff member drives from the Admin Portal (there's no payment gateway
// yet, so "the tenant paid" is asserted by staff rather than a webhook — still a
// real state machine, just a human in the loop instead of Stripe).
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

    // Converts a trial (or recovers an expired/past-due one) into a paid
    // subscription. Not offered from Cancelled — a cancelled tenant needs a
    // deliberate win-back, not a one-click undo.
    public void Activate()
    {
        if (Status == SubscriptionStatus.Active)
            throw new DomainException("Subscription is already active.");
        if (Status == SubscriptionStatus.Cancelled)
            throw new DomainException("Cannot activate a cancelled subscription.");

        Status = SubscriptionStatus.Active;
        ConvertedAt = DateTime.UtcNow;
    }

    // Billing issue on an otherwise-active subscription — a grace-period state, not
    // an immediate cutoff (module access is left alone; see SubscriptionService).
    public void Suspend()
    {
        if (Status != SubscriptionStatus.Active)
            throw new DomainException($"Cannot suspend a subscription in '{Status}' status.");

        Status = SubscriptionStatus.PastDue;
    }

    public void Cancel()
    {
        if (Status == SubscriptionStatus.Cancelled)
            throw new DomainException("Subscription is already cancelled.");

        Status = SubscriptionStatus.Cancelled;
    }

    // Deliberate win-back: restores a cancelled subscription to Active.
    // Kept separate from Activate() so the domain explicitly requires intent
    // rather than letting a cancel be undone by the same one-click path.
    public void Reactivate()
    {
        if (Status != SubscriptionStatus.Cancelled)
            throw new DomainException($"Can only reactivate a cancelled subscription, current status is '{Status}'.");

        Status = SubscriptionStatus.Active;
        ConvertedAt = DateTime.UtcNow;
    }

    public void ChangePlan(string newPlanCode) => PlanCode = newPlanCode;
}
