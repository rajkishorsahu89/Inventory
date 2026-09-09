using ERP.BuildingBlocks.Domain;
using ERP.Platform.Subscriptions;
using Xunit;

namespace ERP.Platform.Tests;

public class OrganisationSubscriptionTests
{
    [Fact]
    public void StartTrial_SetsTrialStatusAndTrialEndsAt()
    {
        var before = DateTime.UtcNow;

        var subscription = OrganisationSubscription.StartTrial(Guid.NewGuid(), "HRMS_ENTERPRISE", trialDays: 14);

        Assert.Equal(SubscriptionStatus.Trial, subscription.Status);
        Assert.NotNull(subscription.TrialEndsAt);
        Assert.True(subscription.TrialEndsAt > before.AddDays(13));
        Assert.True(subscription.TrialEndsAt < before.AddDays(15));
    }

    [Fact]
    public void Expire_WhenTrial_SetsExpiredStatus()
    {
        var subscription = OrganisationSubscription.StartTrial(Guid.NewGuid(), "HRMS_ENTERPRISE", trialDays: 14);

        subscription.Expire();

        Assert.Equal(SubscriptionStatus.Expired, subscription.Status);
    }

    [Fact]
    public void Expire_WhenAlreadyExpired_ThrowsDomainException()
    {
        var subscription = OrganisationSubscription.StartTrial(Guid.NewGuid(), "HRMS_ENTERPRISE", trialDays: 14);
        subscription.Expire();

        Assert.Throws<DomainException>(() => subscription.Expire());
    }

    [Fact]
    public void ExtendTrial_WhenTrial_PushesTrialEndsAtForward()
    {
        var subscription = OrganisationSubscription.StartTrial(Guid.NewGuid(), "HRMS_ENTERPRISE", trialDays: 14);
        var originalEnd = subscription.TrialEndsAt!.Value;

        subscription.ExtendTrial(7);

        Assert.Equal(originalEnd.AddDays(7), subscription.TrialEndsAt);
    }

    [Fact]
    public void ExtendTrial_WhenExpired_ThrowsDomainException()
    {
        var subscription = OrganisationSubscription.StartTrial(Guid.NewGuid(), "HRMS_ENTERPRISE", trialDays: 14);
        subscription.Expire();

        Assert.Throws<DomainException>(() => subscription.ExtendTrial(7));
    }
}
