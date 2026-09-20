using ERP.BuildingBlocks.Domain;
using ERP.Platform.Announcements;

namespace ERP.Platform.Tests;

public class AnnouncementTests
{
    [Fact]
    public void Publish_WithValidData_SetsFields()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var announcement = Announcement.Publish(tenantId, "Office closed Friday", "Office will be closed for a public holiday.", userId, null);

        Assert.Equal(tenantId, announcement.TenantId);
        Assert.Equal("Office closed Friday", announcement.Title);
        Assert.Equal(userId, announcement.PublishedByUserId);
        Assert.Null(announcement.ExpiresOn);
    }

    [Fact]
    public void Publish_WithBlankTitle_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Announcement.Publish(Guid.NewGuid(), " ", "Body", Guid.NewGuid(), null));

    [Fact]
    public void Publish_WithBlankBody_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Announcement.Publish(Guid.NewGuid(), "Title", " ", Guid.NewGuid(), null));

    [Fact]
    public void Publish_WithPastExpiryDate_ThrowsDomainException()
    {
        var yesterday = DateOnly.FromDateTime(DateTimeOffset.UtcNow.Date.AddDays(-1));

        Assert.Throws<DomainException>(() => Announcement.Publish(Guid.NewGuid(), "Title", "Body", Guid.NewGuid(), yesterday));
    }
}
