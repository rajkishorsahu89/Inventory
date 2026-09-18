using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class PayrollRunTests
{
    private static readonly Guid RunBy = Guid.NewGuid();
    private static readonly Guid ApprovedBy = Guid.NewGuid();

    private static PayrollItemInput Input(Guid employeeId) => new()
    {
        EmployeeId = employeeId,
        Basic = 20000m,
        Hra = 8000m,
        SpecialAllowance = 2000m,
        GrossPay = 30000m,
        PfEmployeeContribution = 1800m,
        PfEmployerContribution = 1150.5m,
        PensionContribution = 649.5m,
        TaxDeducted = 500m
    };

    [Fact]
    public void Start_CreatesDraftRun()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);

        Assert.Equal(PayrollRunStatus.Draft, run.Status);
        Assert.Empty(run.Items);
        Assert.Equal(RunBy, run.RunByUserId);
    }

    [Fact]
    public void Start_WithInvalidMonth_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => PayrollRun.Start(Guid.NewGuid(), RunBy, 13, 2026));
    }

    [Fact]
    public void Start_DefaultsToRegularRun()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);

        Assert.Equal(PayrollRunType.Regular, run.RunType);
        Assert.Null(run.Reason);
    }

    [Fact]
    public void Start_OffCycleWithReason_Succeeds()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026, PayrollRunType.OffCycle, "Final settlement");

        Assert.Equal(PayrollRunType.OffCycle, run.RunType);
        Assert.Equal("Final settlement", run.Reason);
    }

    [Fact]
    public void Start_OffCycleWithoutReason_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026, PayrollRunType.OffCycle));
    }

    [Fact]
    public void AddItem_ComputesNetPayCorrectly()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);
        var employeeId = Guid.NewGuid();

        run.AddItem(Input(employeeId));

        var item = Assert.Single(run.Items);
        Assert.Equal(27700m, item.NetPay); // 30000 - 1800 - 500
        Assert.Equal(20000m, item.Basic);
    }

    [Fact]
    public void AddItem_WhenDeductionsExceedGross_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);

        Assert.Throws<DomainException>(() =>
            run.AddItem(Input(Guid.NewGuid()) with { Basic = 700m, Hra = 200m, SpecialAllowance = 100m, GrossPay = 1000m, PfEmployeeContribution = 800m, PfEmployerContribution = 0m, PensionContribution = 0m }));
    }

    [Fact]
    public void AddItem_SameEmployeeTwice_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);
        var employeeId = Guid.NewGuid();
        run.AddItem(Input(employeeId));

        Assert.Throws<DomainException>(() => run.AddItem(Input(employeeId)));
    }

    [Fact]
    public void AddItem_AfterCompleted_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);
        run.AddItem(Input(Guid.NewGuid()));
        run.Complete(ApprovedBy);

        Assert.Throws<DomainException>(() => run.AddItem(Input(Guid.NewGuid())));
    }

    [Fact]
    public void AddItem_AfterDiscarded_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);
        run.Discard();

        Assert.Throws<DomainException>(() => run.AddItem(Input(Guid.NewGuid())));
    }

    [Fact]
    public void Complete_WithNoItems_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);

        Assert.Throws<DomainException>(() => run.Complete(ApprovedBy));
    }

    [Fact]
    public void Complete_WhenAlreadyCompleted_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);
        run.AddItem(Input(Guid.NewGuid()));
        run.Complete(ApprovedBy);

        Assert.Throws<DomainException>(() => run.Complete(ApprovedBy));
    }

    [Fact]
    public void Complete_BySameUserWhoRanIt_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);
        run.AddItem(Input(Guid.NewGuid()));

        Assert.Throws<DomainException>(() => run.Complete(RunBy));
    }

    [Fact]
    public void Complete_ByDifferentUser_RecordsApprover()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);
        run.AddItem(Input(Guid.NewGuid()));

        run.Complete(ApprovedBy);

        Assert.Equal(PayrollRunStatus.Completed, run.Status);
        Assert.Equal(ApprovedBy, run.ApprovedByUserId);
        Assert.NotNull(run.ApprovedAt);
    }

    [Fact]
    public void Discard_FromDraft_SetsDiscardedStatus()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);

        run.Discard();

        Assert.Equal(PayrollRunStatus.Discarded, run.Status);
        Assert.NotNull(run.DiscardedAt);
    }

    [Fact]
    public void Discard_WhenCompleted_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);
        run.AddItem(Input(Guid.NewGuid()));
        run.Complete(ApprovedBy);

        Assert.Throws<DomainException>(() => run.Discard());
    }

    [Fact]
    public void Discard_WhenAlreadyDiscarded_ThrowsDomainException()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);
        run.Discard();

        Assert.Throws<DomainException>(() => run.Discard());
    }

    [Fact]
    public void AddItem_WithBonusLoanAndReimbursement_ComputesNetPayCorrectly()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);

        run.AddItem(Input(Guid.NewGuid()) with
        {
            BonusAmount = 5000m,
            LoanDeduction = 2000m,
            ReimbursementAmount = 1000m
        });

        var item = Assert.Single(run.Items);
        // 30000 + 5000 - 1800 - 500 - 2000 + 1000
        Assert.Equal(31700m, item.NetPay);
    }

    [Fact]
    public void AddItem_WithEsiDeduction_ReducesNetPay()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);

        run.AddItem(Input(Guid.NewGuid()) with
        {
            EsiEmployeeDeduction = 225m,
            EsiEmployerContribution = 975m
        });

        var item = Assert.Single(run.Items);
        // 30000 - 1800 - 225 - 500 (employer contribution never affects NetPay)
        Assert.Equal(27475m, item.NetPay);
    }

    [Fact]
    public void AddItem_WithProfessionalTaxDeduction_ReducesNetPay()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026);

        run.AddItem(Input(Guid.NewGuid()) with { ProfessionalTaxDeducted = 200m });

        var item = Assert.Single(run.Items);
        // 30000 - 1800 - 500 - 200
        Assert.Equal(27500m, item.NetPay);
        Assert.Equal(200m, item.ProfessionalTaxDeducted);
    }

    [Fact]
    public void AddItem_WithGratuityAndLeaveEncashment_IncreasesNetPay()
    {
        var run = PayrollRun.Start(Guid.NewGuid(), RunBy, 3, 2026, PayrollRunType.FinalSettlement, "Final settlement");

        run.AddItem(Input(Guid.NewGuid()) with { GratuityAmount = 173076.92m, LeaveEncashmentAmount = 5769.23m });

        var item = Assert.Single(run.Items);
        // 30000 - 1800 - 500 + 173076.92 + 5769.23 (both non-taxable, added post-tax)
        Assert.Equal(206546.15m, item.NetPay);
        Assert.Equal(173076.92m, item.GratuityAmount);
        Assert.Equal(5769.23m, item.LeaveEncashmentAmount);
    }
}
