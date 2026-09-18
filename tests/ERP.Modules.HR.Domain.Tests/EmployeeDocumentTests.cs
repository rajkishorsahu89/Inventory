using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees.Documents;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class EmployeeDocumentTests
{
    private static EmployeeDocument Upload(bool requiresSignature = false)
        => EmployeeDocument.Upload(
            Guid.NewGuid(), Guid.NewGuid(), "offer-letter.pdf", "application/pdf", 1024,
            EmployeeDocumentCategory.Contract, "storage-key", Guid.NewGuid(), requiresSignature);

    [Fact]
    public void Upload_WithValidData_SetsFields()
    {
        var document = Upload(requiresSignature: true);

        Assert.Equal("offer-letter.pdf", document.FileName);
        Assert.True(document.RequiresSignature);
        Assert.Null(document.SignedAt);
    }

    [Fact]
    public void Sign_WhenRequiresSignature_SetsSignatureFields()
    {
        var document = Upload(requiresSignature: true);
        var signedByUserId = Guid.NewGuid();

        document.Sign(signedByUserId, "Anita Rao");

        Assert.NotNull(document.SignedAt);
        Assert.Equal(signedByUserId, document.SignedByUserId);
        Assert.Equal("Anita Rao", document.SignatureName);
    }

    [Fact]
    public void Sign_WhenDoesNotRequireSignature_ThrowsDomainException()
    {
        var document = Upload(requiresSignature: false);

        Assert.Throws<DomainException>(() => document.Sign(Guid.NewGuid(), "Anita Rao"));
    }

    [Fact]
    public void Sign_WhenAlreadySigned_ThrowsDomainException()
    {
        var document = Upload(requiresSignature: true);
        document.Sign(Guid.NewGuid(), "Anita Rao");

        Assert.Throws<DomainException>(() => document.Sign(Guid.NewGuid(), "Anita Rao"));
    }

    [Fact]
    public void Sign_WithBlankSignatureName_ThrowsDomainException()
    {
        var document = Upload(requiresSignature: true);

        Assert.Throws<DomainException>(() => document.Sign(Guid.NewGuid(), "  "));
    }
}
