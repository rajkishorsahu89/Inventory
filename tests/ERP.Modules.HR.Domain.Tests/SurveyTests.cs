using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Surveys;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class SurveyTests
{
    [Fact]
    public void Create_WithValidData_StartsAsDraft()
    {
        var survey = Survey.Create(Guid.NewGuid(), "Q3 eNPS", "How likely are you to recommend us?", Guid.NewGuid());

        Assert.Equal(SurveyStatus.Draft, survey.Status);
        Assert.Null(survey.PublishedAt);
    }

    [Fact]
    public void Create_WithBlankTitle_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Survey.Create(Guid.NewGuid(), " ", null, Guid.NewGuid()));

    [Fact]
    public void Publish_WhenDraft_SetsPublishedStatus()
    {
        var survey = Survey.Create(Guid.NewGuid(), "Q3 eNPS", null, Guid.NewGuid());

        survey.Publish();

        Assert.Equal(SurveyStatus.Published, survey.Status);
        Assert.NotNull(survey.PublishedAt);
    }

    [Fact]
    public void Publish_WhenAlreadyPublished_ThrowsDomainException()
    {
        var survey = Survey.Create(Guid.NewGuid(), "Q3 eNPS", null, Guid.NewGuid());
        survey.Publish();

        Assert.Throws<DomainException>(() => survey.Publish());
    }

    [Fact]
    public void Close_WhenPublished_SetsClosedStatus()
    {
        var survey = Survey.Create(Guid.NewGuid(), "Q3 eNPS", null, Guid.NewGuid());
        survey.Publish();

        survey.Close();

        Assert.Equal(SurveyStatus.Closed, survey.Status);
    }

    [Fact]
    public void Close_WhenDraft_ThrowsDomainException()
    {
        var survey = Survey.Create(Guid.NewGuid(), "Q3 eNPS", null, Guid.NewGuid());

        Assert.Throws<DomainException>(() => survey.Close());
    }

    [Fact]
    public void Create_WithTargetingAndScheduling_SetsFields()
    {
        var departmentId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var closeDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7));

        var survey = Survey.Create(
            Guid.NewGuid(), "Q3 eNPS", null, Guid.NewGuid(),
            question: "How supported do you feel?", departmentId: departmentId, branchId: branchId, scheduledCloseDate: closeDate);

        Assert.Equal("How supported do you feel?", survey.Question);
        Assert.Equal(departmentId, survey.DepartmentId);
        Assert.Equal(branchId, survey.BranchId);
        Assert.Equal(closeDate, survey.ScheduledCloseDate);
    }

    [Fact]
    public void Create_WithBlankQuestion_LeavesQuestionNull()
    {
        var survey = Survey.Create(Guid.NewGuid(), "Q3 eNPS", null, Guid.NewGuid(), question: "  ");

        Assert.Null(survey.Question);
    }
}

public class SurveyResponseTests
{
    [Fact]
    public void Submit_WithValidScore_SetsFields()
    {
        var surveyId = Guid.NewGuid();

        var response = SurveyResponse.Submit(Guid.NewGuid(), surveyId, 9, "Great place to work.");

        Assert.Equal(surveyId, response.SurveyId);
        Assert.Equal(9, response.Score);
        Assert.Equal("Great place to work.", response.Comment);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void Submit_WithOutOfRangeScore_ThrowsDomainException(int score)
        => Assert.Throws<DomainException>(() => SurveyResponse.Submit(Guid.NewGuid(), Guid.NewGuid(), score, null));
}
