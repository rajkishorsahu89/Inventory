using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Activities;

namespace ERP.Modules.Crm.Domain.Tests;

public class CrmActivityTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var opportunityId = Guid.NewGuid();
        var occurredAt = DateTime.UtcNow.AddDays(-1);

        var activity = CrmActivity.Create(Guid.NewGuid(), opportunityId, ActivityType.Call, "Intro call.", occurredAt);

        Assert.Equal(opportunityId, activity.OpportunityId);
        Assert.Null(activity.LeadId);
        Assert.Equal(ActivityType.Call, activity.Type);
        Assert.Equal("Intro call.", activity.Notes);
        Assert.Equal(occurredAt, activity.OccurredAt);
    }

    [Fact]
    public void Create_WithBlankNotes_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => CrmActivity.Create(Guid.NewGuid(), Guid.NewGuid(), ActivityType.Note, "  ", DateTime.UtcNow));

    [Fact]
    public void CreateForLead_WithValidData_SetsFields()
    {
        var leadId = Guid.NewGuid();
        var occurredAt = DateTime.UtcNow.AddDays(-1);

        var activity = CrmActivity.CreateForLead(Guid.NewGuid(), leadId, ActivityType.Email, "Sent pricing info.", occurredAt);

        Assert.Equal(leadId, activity.LeadId);
        Assert.Null(activity.OpportunityId);
        Assert.Equal(ActivityType.Email, activity.Type);
        Assert.Equal("Sent pricing info.", activity.Notes);
        Assert.Equal(occurredAt, activity.OccurredAt);
    }

    [Fact]
    public void CreateForLead_WithBlankNotes_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => CrmActivity.CreateForLead(Guid.NewGuid(), Guid.NewGuid(), ActivityType.Note, "  ", DateTime.UtcNow));

    [Fact]
    public void CreateForLead_WithNoSubject_LeavesSubjectNull()
    {
        var activity = CrmActivity.CreateForLead(Guid.NewGuid(), Guid.NewGuid(), ActivityType.Call, "Left a voicemail.", DateTime.UtcNow);

        Assert.Null(activity.Subject);
    }

    [Fact]
    public void CreateForLead_WithSubject_SetsSubject()
    {
        var activity = CrmActivity.CreateForLead(
            Guid.NewGuid(), Guid.NewGuid(), ActivityType.Email, "Here is the pricing you asked for.", DateTime.UtcNow, "Pricing information");

        Assert.Equal("Pricing information", activity.Subject);
    }

    [Fact]
    public void CreateForContact_WithSubject_SetsSubject()
    {
        var activity = CrmActivity.CreateForContact(
            Guid.NewGuid(), Guid.NewGuid(), ActivityType.Email, "Following up on our call.", DateTime.UtcNow, "Following up");

        Assert.Equal("Following up", activity.Subject);
    }

    [Fact]
    public void CreateForContact_WithBlankSubject_LeavesSubjectNull()
    {
        var activity = CrmActivity.CreateForContact(
            Guid.NewGuid(), Guid.NewGuid(), ActivityType.Note, "Called, no answer.", DateTime.UtcNow, "   ");

        Assert.Null(activity.Subject);
    }
}
