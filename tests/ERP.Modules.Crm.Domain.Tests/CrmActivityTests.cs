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
        Assert.Equal(ActivityType.Call, activity.Type);
        Assert.Equal("Intro call.", activity.Notes);
        Assert.Equal(occurredAt, activity.OccurredAt);
    }

    [Fact]
    public void Create_WithBlankNotes_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => CrmActivity.Create(Guid.NewGuid(), Guid.NewGuid(), ActivityType.Note, "  ", DateTime.UtcNow));
}
