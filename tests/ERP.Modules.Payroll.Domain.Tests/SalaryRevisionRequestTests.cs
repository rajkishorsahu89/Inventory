using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.SalaryRevisions;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class SalaryRevisionRequestTests
{
    private static SalaryRevisionRequest CreateRequest()
        => SalaryRevisionRequest.Request(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            20000m, 8000m, 2000m,
            24000m, 9600m, 2400m,
            new DateOnly(2026, 4, 1), "Annual performance raise");

    [Fact]
    public void Request_WithValidData_ComputesGrossFigures()
    {
        var request = CreateRequest();

        Assert.Equal(30000m, request.CurrentGross);
        Assert.Equal(36000m, request.ProposedGross);
        Assert.Equal(SalaryRevisionStatus.Pending, request.Status);
    }

    [Fact]
    public void Request_WithZeroProposedBasic_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            SalaryRevisionRequest.Request(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                20000m, 8000m, 2000m, 0m, 8000m, 2000m,
                new DateOnly(2026, 4, 1), "Raise"));
    }

    [Fact]
    public void Request_WithBlankReason_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            SalaryRevisionRequest.Request(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                20000m, 8000m, 2000m, 24000m, 9600m, 2400m,
                new DateOnly(2026, 4, 1), "  "));
    }

    [Fact]
    public void Approve_WhenPending_SetsApprovedStatus()
    {
        var request = CreateRequest();
        var approverId = Guid.NewGuid();

        request.Approve(approverId);

        Assert.Equal(SalaryRevisionStatus.Approved, request.Status);
        Assert.Equal(approverId, request.DecidedBy);
        Assert.NotNull(request.DecidedAt);
    }

    [Fact]
    public void Reject_WhenPending_SetsRejectedStatusWithReason()
    {
        var request = CreateRequest();

        request.Reject(Guid.NewGuid(), "Budget freeze this quarter.");

        Assert.Equal(SalaryRevisionStatus.Rejected, request.Status);
        Assert.Equal("Budget freeze this quarter.", request.RejectionReason);
    }

    [Fact]
    public void Reject_WithBlankReason_ThrowsDomainException()
    {
        var request = CreateRequest();

        Assert.Throws<DomainException>(() => request.Reject(Guid.NewGuid(), " "));
    }

    [Fact]
    public void Approve_WhenAlreadyDecided_ThrowsDomainException()
    {
        var request = CreateRequest();
        request.Approve(Guid.NewGuid());

        Assert.Throws<DomainException>(() => request.Approve(Guid.NewGuid()));
    }
}
