using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.EsiProfiles;
using Xunit;

namespace ERP.Modules.Benefits.Tests;

public class EmployeeEsiProfileTests
{
    [Fact]
    public void Enrol_WithValidEsiNumber_IsEsiApplicable()
    {
        var profile = EmployeeEsiProfile.Enrol(Guid.NewGuid(), Guid.NewGuid(), "1234567890123456", new DateOnly(2026, 1, 1));

        Assert.True(profile.EsiApplicable);
    }

    [Fact]
    public void Enrol_WithEmptyEsiNumber_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            EmployeeEsiProfile.Enrol(Guid.NewGuid(), Guid.NewGuid(), "", new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void OptOut_WhenApplicable_SetsNotApplicable()
    {
        var profile = EmployeeEsiProfile.Enrol(Guid.NewGuid(), Guid.NewGuid(), "1234567890123456", new DateOnly(2026, 1, 1));

        profile.OptOut(new DateOnly(2026, 6, 30));

        Assert.False(profile.EsiApplicable);
    }

    [Fact]
    public void OptOut_WhenAlreadyOptedOut_ThrowsDomainException()
    {
        var profile = EmployeeEsiProfile.Enrol(Guid.NewGuid(), Guid.NewGuid(), "1234567890123456", new DateOnly(2026, 1, 1));
        profile.OptOut(new DateOnly(2026, 6, 30));

        Assert.Throws<DomainException>(() => profile.OptOut(new DateOnly(2026, 7, 1)));
    }
}
