using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.PfProfiles;
using Xunit;

namespace ERP.Modules.Benefits.Tests;

public class EmployeePfProfileTests
{
    [Fact]
    public void Enrol_WithValidUan_IsPfApplicable()
    {
        var profile = EmployeePfProfile.Enrol(Guid.NewGuid(), Guid.NewGuid(), "123456789012", pensionApplicable: true, voluntaryPfPercentage: 0m, new DateOnly(2026, 1, 1));

        Assert.True(profile.PfApplicable);
    }

    [Fact]
    public void Enrol_WithEmptyUan_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            EmployeePfProfile.Enrol(Guid.NewGuid(), Guid.NewGuid(), "", true, 0m, new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void Enrol_WithVoluntaryPercentageOver100_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            EmployeePfProfile.Enrol(Guid.NewGuid(), Guid.NewGuid(), "123456789012", true, 150m, new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void OptOut_WhenApplicable_SetsNotApplicable()
    {
        var profile = EmployeePfProfile.Enrol(Guid.NewGuid(), Guid.NewGuid(), "123456789012", true, 0m, new DateOnly(2026, 1, 1));

        profile.OptOut(new DateOnly(2026, 6, 30));

        Assert.False(profile.PfApplicable);
    }

    [Fact]
    public void OptOut_WhenAlreadyOptedOut_ThrowsDomainException()
    {
        var profile = EmployeePfProfile.Enrol(Guid.NewGuid(), Guid.NewGuid(), "123456789012", true, 0m, new DateOnly(2026, 1, 1));
        profile.OptOut(new DateOnly(2026, 6, 30));

        Assert.Throws<DomainException>(() => profile.OptOut(new DateOnly(2026, 7, 1)));
    }
}
