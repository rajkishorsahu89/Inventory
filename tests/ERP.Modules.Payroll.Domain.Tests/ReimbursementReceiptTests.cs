using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Reimbursements;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class ReimbursementReceiptTests
{
    [Fact]
    public void Upload_WithValidData_SetsFields()
    {
        var tenantId = Guid.NewGuid();
        var claimId = Guid.NewGuid();
        var uploadedBy = Guid.NewGuid();

        var receipt = ReimbursementReceipt.Upload(
            tenantId, claimId, "taxi-bill.pdf", "application/pdf", 2048, "aa/bb/cc.pdf", uploadedBy);

        Assert.Equal(claimId, receipt.ClaimId);
        Assert.Equal("taxi-bill.pdf", receipt.FileName);
        Assert.Equal(2048, receipt.SizeBytes);
        Assert.Equal("aa/bb/cc.pdf", receipt.StorageKey);
        Assert.Equal(uploadedBy, receipt.UploadedByUserId);
    }

    [Fact]
    public void Upload_WithZeroSize_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            ReimbursementReceipt.Upload(Guid.NewGuid(), Guid.NewGuid(), "bill.pdf", "application/pdf", 0, "key", Guid.NewGuid()));
    }

    [Fact]
    public void Upload_ExceedingMaxSize_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            ReimbursementReceipt.Upload(
                Guid.NewGuid(), Guid.NewGuid(), "bill.pdf", "application/pdf",
                ReimbursementReceipt.MaxSizeBytes + 1, "key", Guid.NewGuid()));
    }

    [Fact]
    public void Upload_WithBlankFileName_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            ReimbursementReceipt.Upload(Guid.NewGuid(), Guid.NewGuid(), "  ", "application/pdf", 1024, "key", Guid.NewGuid()));
    }

    [Fact]
    public void Upload_WithLongFileName_TruncatesTo255Characters()
    {
        var longName = new string('a', 300) + ".pdf";

        var receipt = ReimbursementReceipt.Upload(
            Guid.NewGuid(), Guid.NewGuid(), longName, "application/pdf", 1024, "key", Guid.NewGuid());

        Assert.Equal(255, receipt.FileName.Length);
    }
}
