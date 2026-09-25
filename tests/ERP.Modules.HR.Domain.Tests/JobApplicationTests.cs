using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class JobApplicationTests
{
    private static JobApplication CreateApplication()
        => JobApplication.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Create_WithValidData_StartsAtApplied()
    {
        var application = CreateApplication();

        Assert.Equal(JobApplicationStage.Applied, application.Stage);
    }

    [Fact]
    public void AdvanceStage_MovesForwardThroughPipeline()
    {
        var application = CreateApplication();

        application.AdvanceStage(JobApplicationStage.Screening, null);
        application.AdvanceStage(JobApplicationStage.Interview, null);
        application.AdvanceStage(JobApplicationStage.Offer, null);

        Assert.Equal(JobApplicationStage.Offer, application.Stage);
    }

    [Fact]
    public void AdvanceStage_Backward_ThrowsDomainException()
    {
        var application = CreateApplication();
        application.AdvanceStage(JobApplicationStage.Screening, null);
        application.AdvanceStage(JobApplicationStage.Interview, null);

        Assert.Throws<DomainException>(() => application.AdvanceStage(JobApplicationStage.Screening, null));
    }

    [Fact]
    public void Hire_BeforeReachingOfferStage_ThrowsDomainException()
    {
        var application = CreateApplication();
        application.AdvanceStage(JobApplicationStage.Screening, null);
        application.AdvanceStage(JobApplicationStage.Interview, null);

        Assert.Throws<DomainException>(() => application.Hire(Guid.NewGuid()));
    }

    [Fact]
    public void Hire_AtApplied_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => CreateApplication().Hire(Guid.NewGuid()));

    [Fact]
    public void Hire_AtOfferStage_SetsHiredAndRecordsEmployeeId()
    {
        var application = CreateApplication();
        application.AdvanceStage(JobApplicationStage.Screening, null);
        application.AdvanceStage(JobApplicationStage.Interview, null);
        application.AdvanceStage(JobApplicationStage.Offer, null);
        var employeeId = Guid.NewGuid();

        application.Hire(employeeId);

        Assert.Equal(JobApplicationStage.Hired, application.Stage);
        Assert.Equal(employeeId, application.HiredEmployeeId);
    }

    [Fact]
    public void Hire_WhenAlreadyHired_ThrowsDomainException()
    {
        var application = CreateApplication();
        application.AdvanceStage(JobApplicationStage.Screening, null);
        application.AdvanceStage(JobApplicationStage.Interview, null);
        application.AdvanceStage(JobApplicationStage.Offer, null);
        application.Hire(Guid.NewGuid());

        Assert.Throws<DomainException>(() => application.Hire(Guid.NewGuid()));
    }

    [Fact]
    public void Reject_WhenAlreadyHired_ThrowsDomainException()
    {
        var application = CreateApplication();
        application.AdvanceStage(JobApplicationStage.Screening, null);
        application.AdvanceStage(JobApplicationStage.Interview, null);
        application.AdvanceStage(JobApplicationStage.Offer, null);
        application.Hire(Guid.NewGuid());

        Assert.Throws<DomainException>(() => application.Reject("Changed mind"));
    }
}
