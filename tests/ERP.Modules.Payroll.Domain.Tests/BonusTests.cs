using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Bonuses;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class BonusTests
{
    [Fact]
    public void Grant_CreatesPendingBonus()
    {
        var bonus = Bonus.Grant(Guid.NewGuid(), Guid.NewGuid(), 10000m, "Diwali bonus", Guid.NewGuid());

        Assert.Equal(BonusStatus.Pending, bonus.Status);
    }

    [Fact]
    public void Grant_WithZeroAmount_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Bonus.Grant(Guid.NewGuid(), Guid.NewGuid(), 0m, "Reason", Guid.NewGuid()));
    }

    [Fact]
    public void MarkPaid_SetsStatusAndPayrollRunId()
    {
        var bonus = Bonus.Grant(Guid.NewGuid(), Guid.NewGuid(), 10000m, "Diwali bonus", Guid.NewGuid());
        var runId = Guid.NewGuid();

        bonus.MarkPaid(runId);

        Assert.Equal(BonusStatus.Paid, bonus.Status);
        Assert.Equal(runId, bonus.PayrollRunId);
    }

    [Fact]
    public void MarkPaid_WhenAlreadyPaid_ThrowsDomainException()
    {
        var bonus = Bonus.Grant(Guid.NewGuid(), Guid.NewGuid(), 10000m, "Diwali bonus", Guid.NewGuid());
        bonus.MarkPaid(Guid.NewGuid());

        Assert.Throws<DomainException>(() => bonus.MarkPaid(Guid.NewGuid()));
    }

    [Fact]
    public void RevertToPending_ClearsPayrollRunId()
    {
        var bonus = Bonus.Grant(Guid.NewGuid(), Guid.NewGuid(), 10000m, "Diwali bonus", Guid.NewGuid());
        bonus.MarkPaid(Guid.NewGuid());

        bonus.RevertToPending();

        Assert.Equal(BonusStatus.Pending, bonus.Status);
        Assert.Null(bonus.PayrollRunId);
    }

    [Fact]
    public void RevertToPending_WhenNotPaid_ThrowsDomainException()
    {
        var bonus = Bonus.Grant(Guid.NewGuid(), Guid.NewGuid(), 10000m, "Diwali bonus", Guid.NewGuid());

        Assert.Throws<DomainException>(() => bonus.RevertToPending());
    }
}
