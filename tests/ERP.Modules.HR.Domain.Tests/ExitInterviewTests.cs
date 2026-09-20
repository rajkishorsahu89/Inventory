using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Offboarding;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class ExitInterviewTests
{
    [Fact]
    public void Record_WithValidData_SetsFields()
    {
        var employeeId = Guid.NewGuid();
        var conductedByUserId = Guid.NewGuid();

        var interview = ExitInterview.Record(
            Guid.NewGuid(), employeeId, ExitReason.CareerGrowth, "Looking for a bigger scope role.",
            true, ExitSentiment.Positive, conductedByUserId);

        Assert.Equal(employeeId, interview.EmployeeId);
        Assert.Equal(ExitReason.CareerGrowth, interview.Reason);
        Assert.True(interview.RehireEligible);
        Assert.Equal(ExitSentiment.Positive, interview.Sentiment);
        Assert.Equal(conductedByUserId, interview.ConductedByUserId);
    }

    [Fact]
    public void Record_WithBlankFeedback_ThrowsDomainException()
        => Assert.Throws<DomainException>(() =>
            ExitInterview.Record(Guid.NewGuid(), Guid.NewGuid(), ExitReason.Other, "  ", false, ExitSentiment.Neutral, Guid.NewGuid()));
}
