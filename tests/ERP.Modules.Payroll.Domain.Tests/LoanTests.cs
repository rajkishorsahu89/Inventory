using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Loans;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class LoanTests
{
    [Fact]
    public void Request_CreatesPendingLoan()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 60000m, 5000m, "Medical emergency");

        Assert.Equal(LoanStatus.Pending, loan.Status);
        Assert.Equal(0, loan.OutstandingBalance);
    }

    [Fact]
    public void Request_WithEmiExceedingPrincipal_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 10000m, 20000m, "Purpose"));
    }

    [Fact]
    public void Approve_ActivatesLoanAndSetsOutstandingBalance()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 60000m, 5000m, "Purpose");
        var approverId = Guid.NewGuid();

        loan.Approve(approverId);

        Assert.Equal(LoanStatus.Active, loan.Status);
        Assert.Equal(60000m, loan.OutstandingBalance);
        Assert.Equal(approverId, loan.DecidedBy);
        Assert.NotNull(loan.DisbursedOn);
    }

    [Fact]
    public void Approve_WhenAlreadyDecided_ThrowsDomainException()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 60000m, 5000m, "Purpose");
        loan.Approve(Guid.NewGuid());

        Assert.Throws<DomainException>(() => loan.Approve(Guid.NewGuid()));
    }

    [Fact]
    public void Reject_MarksLoanRejected()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 60000m, 5000m, "Purpose");

        loan.Reject(Guid.NewGuid());

        Assert.Equal(LoanStatus.Rejected, loan.Status);
    }

    [Fact]
    public void RecordRepayment_ReducesOutstandingBalance()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 60000m, 5000m, "Purpose");
        loan.Approve(Guid.NewGuid());

        loan.RecordRepayment(5000m);

        Assert.Equal(55000m, loan.OutstandingBalance);
        Assert.Equal(LoanStatus.Active, loan.Status);
    }

    [Fact]
    public void RecordRepayment_ExceedingBalance_ThrowsDomainException()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 60000m, 5000m, "Purpose");
        loan.Approve(Guid.NewGuid());

        Assert.Throws<DomainException>(() => loan.RecordRepayment(70000m));
    }

    [Fact]
    public void RecordRepayment_ReachingZero_ClosesLoan()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 5000m, 5000m, "Purpose");
        loan.Approve(Guid.NewGuid());

        loan.RecordRepayment(5000m);

        Assert.Equal(0, loan.OutstandingBalance);
        Assert.Equal(LoanStatus.Closed, loan.Status);
    }

    [Fact]
    public void RecordRepayment_WhenNotActive_ThrowsDomainException()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 60000m, 5000m, "Purpose");

        Assert.Throws<DomainException>(() => loan.RecordRepayment(1000m));
    }

    [Fact]
    public void ReverseRepayment_ReopensClosedLoan()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 5000m, 5000m, "Purpose");
        loan.Approve(Guid.NewGuid());
        loan.RecordRepayment(5000m);

        loan.ReverseRepayment(5000m);

        Assert.Equal(LoanStatus.Active, loan.Status);
        Assert.Equal(5000m, loan.OutstandingBalance);
    }

    [Fact]
    public void ReverseRepayment_OnStillActiveLoan_RestoresBalanceWithoutChangingStatus()
    {
        var loan = Loan.Request(Guid.NewGuid(), Guid.NewGuid(), 60000m, 5000m, "Purpose");
        loan.Approve(Guid.NewGuid());
        loan.RecordRepayment(5000m);

        loan.ReverseRepayment(5000m);

        Assert.Equal(LoanStatus.Active, loan.Status);
        Assert.Equal(60000m, loan.OutstandingBalance);
    }
}
