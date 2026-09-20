using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Certifications;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class CertificationTests
{
    [Fact]
    public void Add_WithValidData_SetsFields()
    {
        var employeeId = Guid.NewGuid();

        var certification = Certification.Add(
            Guid.NewGuid(), employeeId, "AWS Certified Solutions Architect", "Amazon Web Services",
            new DateOnly(2025, 1, 1), new DateOnly(2028, 1, 1));

        Assert.Equal(employeeId, certification.EmployeeId);
        Assert.Equal("AWS Certified Solutions Architect", certification.Name);
        Assert.Equal(new DateOnly(2028, 1, 1), certification.ExpiresOn);
    }

    [Fact]
    public void Add_WithBlankName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() =>
            Certification.Add(Guid.NewGuid(), Guid.NewGuid(), " ", null, new DateOnly(2025, 1, 1), null));

    [Fact]
    public void Add_WithExpiryBeforeIssue_ThrowsDomainException()
        => Assert.Throws<DomainException>(() =>
            Certification.Add(Guid.NewGuid(), Guid.NewGuid(), "Cert", null, new DateOnly(2025, 1, 1), new DateOnly(2024, 1, 1)));

    [Fact]
    public void Add_WithNoExpiry_Succeeds()
    {
        var certification = Certification.Add(Guid.NewGuid(), Guid.NewGuid(), "Cert", null, new DateOnly(2025, 1, 1), null);

        Assert.Null(certification.ExpiresOn);
    }
}
