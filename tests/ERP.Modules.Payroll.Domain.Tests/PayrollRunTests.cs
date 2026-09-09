using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class PayrollRunTests
{
    [Fact]
    public void Start_CreatesDraftRun()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), 3, 2026);

        Assert.Equal(PayrollRunStatus.Draft, run.Status);
        Assert.Empty(run.Items);
    }

    [Fact]
    public void Start_WithInvalidMonth_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => PayrollRun.Start(Guid.NewGuid(), 13, 2026));
    }

    [Fact]
    public void AddItem_ComputesNetPayCorrectly()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), 3, 2026);
        var employeeId = Guid.NewGuid();

        run.AddItem(employeeId, grossPay: 30000m, pfEmployeeContribution: 1800m, pfEmployerContribution: 1150.5m, pensionContribution: 649.5m, taxDeducted: 500m);

        var item = Assert.Single(run.Items);
        Assert.Equal(27700m, item.NetPay); // 30000 - 1800 - 500
    }

    [Fact]
    public void AddItem_WhenDeductionsExceedGross_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), 3, 2026);

        Assert.Throws<DomainException>(() =>
            run.AddItem(Guid.NewGuid(), grossPay: 1000m, pfEmployeeContribution: 800m, pfEmployerContribution: 0m, pensionContribution: 0m, taxDeducted: 500m));
    }

    [Fact]
    public void AddItem_SameEmployeeTwice_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), 3, 2026);
        var employeeId = Guid.NewGuid();
        run.AddItem(employeeId, 30000m, 1800m, 1150.5m, 649.5m, 500m);

        Assert.Throws<DomainException>(() =>
            run.AddItem(employeeId, 30000m, 1800m, 1150.5m, 649.5m, 500m));
    }

    [Fact]
    public void AddItem_AfterCompleted_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), 3, 2026);
        run.AddItem(Guid.NewGuid(), 30000m, 1800m, 1150.5m, 649.5m, 500m);
        run.Complete();

        Assert.Throws<DomainException>(() =>
            run.AddItem(Guid.NewGuid(), 30000m, 1800m, 1150.5m, 649.5m, 500m));
    }

    [Fact]
    public void Complete_WithNoItems_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), 3, 2026);

        Assert.Throws<DomainException>(() => run.Complete());
    }

    [Fact]
    public void Complete_WhenAlreadyCompleted_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), 3, 2026);
        run.AddItem(Guid.NewGuid(), 30000m, 1800m, 1150.5m, 649.5m, 500m);
        run.Complete();

        Assert.Throws<DomainException>(() => run.Complete());
    }
}
