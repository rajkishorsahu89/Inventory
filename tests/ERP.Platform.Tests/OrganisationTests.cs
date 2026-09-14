using ERP.BuildingBlocks.Domain;
using ERP.Platform.Organisations;

namespace ERP.Platform.Tests;

public class OrganisationTests
{
    [Fact]
    public void UpdateComplianceProfile_WithValidData_SetsFields()
    {
        var organisation = Organisation.Create("Acme Inc");

        organisation.UpdateComplianceProfile("ABCDE1234F", "ABCD12345E", "221B Baker Street, London");

        Assert.Equal("ABCDE1234F", organisation.Pan);
        Assert.Equal("ABCD12345E", organisation.Tan);
        Assert.Equal("221B Baker Street, London", organisation.RegisteredAddress);
    }

    [Fact]
    public void UpdateComplianceProfile_WithNulls_ClearsPanAndTan()
    {
        var organisation = Organisation.Create("Acme Inc");
        organisation.UpdateComplianceProfile("ABCDE1234F", "ABCD12345E", "Somewhere");

        organisation.UpdateComplianceProfile(null, null, null);

        Assert.Null(organisation.Pan);
        Assert.Null(organisation.Tan);
        Assert.Null(organisation.RegisteredAddress);
    }

    [Fact]
    public void UpdateComplianceProfile_WithMalformedPan_ThrowsDomainException()
    {
        var organisation = Organisation.Create("Acme Inc");

        Assert.Throws<DomainException>(() => organisation.UpdateComplianceProfile("not-a-pan", null, null));
    }

    [Fact]
    public void UpdateComplianceProfile_WithMalformedTan_ThrowsDomainException()
    {
        var organisation = Organisation.Create("Acme Inc");

        Assert.Throws<DomainException>(() => organisation.UpdateComplianceProfile(null, "not-a-tan", null));
    }
}
