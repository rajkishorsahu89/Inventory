using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Reimbursements;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class ReimbursementClaimTests
{
    private static ReimbursementClaim NewClaim(decimal amount = 1500m) => ReimbursementClaim.Submit(
        Guid.NewGuid(), Guid.NewGuid(), ReimbursementCategory.Travel, amount, DateOnly.FromDateTime(DateTime.UtcNow), "Client visit");

    [Fact]
    public void Submit_CreatesPendingClaim()
    {
        var claim = NewClaim();

        Assert.Equal(ReimbursementStatus.Pending, claim.Status);
    }

    [Fact]
    public void Submit_WithZeroAmount_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            ReimbursementClaim.Submit(Guid.NewGuid(), Guid.NewGuid(), ReimbursementCategory.Other, 0m, DateOnly.FromDateTime(DateTime.UtcNow), "Desc"));
    }

    [Fact]
    public void Approve_MarksClaimApproved()
    {
        var claim = NewClaim();
        var approverId = Guid.NewGuid();

        claim.Approve(approverId);

        Assert.Equal(ReimbursementStatus.Approved, claim.Status);
        Assert.Equal(approverId, claim.DecidedBy);
    }

    [Fact]
    public void Approve_WhenAlreadyDecided_ThrowsDomainException()
    {
        var claim = NewClaim();
        claim.Approve(Guid.NewGuid());

        Assert.Throws<DomainException>(() => claim.Approve(Guid.NewGuid()));
    }

    [Fact]
    public void AutoApprove_MarksClaimApprovedWithNoDecider()
    {
        var claim = NewClaim();

        claim.AutoApprove();

        Assert.Equal(ReimbursementStatus.Approved, claim.Status);
        Assert.Null(claim.DecidedBy);
        Assert.NotNull(claim.DecidedAt);
    }

    [Fact]
    public void AutoApprove_WhenAlreadyDecided_ThrowsDomainException()
    {
        var claim = NewClaim();
        claim.Approve(Guid.NewGuid());

        Assert.Throws<DomainException>(() => claim.AutoApprove());
    }

    [Fact]
    public void Reject_MarksClaimRejected()
    {
        var claim = NewClaim();

        claim.Reject(Guid.NewGuid());

        Assert.Equal(ReimbursementStatus.Rejected, claim.Status);
    }

    [Fact]
    public void MarkPaid_WhenApproved_SetsPaidAndPayrollRunId()
    {
        var claim = NewClaim();
        claim.Approve(Guid.NewGuid());
        var runId = Guid.NewGuid();

        claim.MarkPaid(runId);

        Assert.Equal(ReimbursementStatus.Paid, claim.Status);
        Assert.Equal(runId, claim.PayrollRunId);
    }

    [Fact]
    public void MarkPaid_WhenNotApproved_ThrowsDomainException()
    {
        var claim = NewClaim();

        Assert.Throws<DomainException>(() => claim.MarkPaid(Guid.NewGuid()));
    }

    [Fact]
    public void RevertToApproved_ClearsPayrollRunId()
    {
        var claim = NewClaim();
        claim.Approve(Guid.NewGuid());
        claim.MarkPaid(Guid.NewGuid());

        claim.RevertToApproved();

        Assert.Equal(ReimbursementStatus.Approved, claim.Status);
        Assert.Null(claim.PayrollRunId);
    }

    [Fact]
    public void RevertToApproved_WhenNotPaid_ThrowsDomainException()
    {
        var claim = NewClaim();
        claim.Approve(Guid.NewGuid());

        Assert.Throws<DomainException>(() => claim.RevertToApproved());
    }
}
