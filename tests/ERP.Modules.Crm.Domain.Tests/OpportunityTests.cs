using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Opportunities;

namespace ERP.Modules.Crm.Domain.Tests;

public class OpportunityTests
{
    private static Opportunity CreateOpportunity()
        => Opportunity.Create(Guid.NewGuid(), Guid.NewGuid(), "New deal", 50000m, null);

    [Fact]
    public void Create_SetsStageToQualification()
    {
        var opportunity = CreateOpportunity();

        Assert.Equal(OpportunityStage.Qualification, opportunity.Stage);
    }

    [Fact]
    public void Create_WithNegativeValue_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Opportunity.Create(Guid.NewGuid(), Guid.NewGuid(), "Deal", -1m, null));

    [Fact]
    public void AdvanceStage_MovesThroughOpenStagesInOrder()
    {
        var opportunity = CreateOpportunity();

        opportunity.AdvanceStage();
        Assert.Equal(OpportunityStage.Proposal, opportunity.Stage);

        opportunity.AdvanceStage();
        Assert.Equal(OpportunityStage.Negotiation, opportunity.Stage);
    }

    [Fact]
    public void AdvanceStage_PastNegotiation_ThrowsDomainException()
    {
        var opportunity = CreateOpportunity();
        opportunity.AdvanceStage();
        opportunity.AdvanceStage();

        Assert.Throws<DomainException>(() => opportunity.AdvanceStage());
    }

    [Fact]
    public void AdvanceStage_WhenClosed_ThrowsDomainException()
    {
        var opportunity = CreateOpportunity();
        opportunity.MarkWon();

        Assert.Throws<DomainException>(() => opportunity.AdvanceStage());
    }

    [Fact]
    public void MarkWon_FromOpenStage_SetsStageToWon()
    {
        var opportunity = CreateOpportunity();

        opportunity.MarkWon();

        Assert.Equal(OpportunityStage.Won, opportunity.Stage);
    }

    [Fact]
    public void MarkLost_FromOpenStage_SetsStageToLost()
    {
        var opportunity = CreateOpportunity();

        opportunity.MarkLost();

        Assert.Equal(OpportunityStage.Lost, opportunity.Stage);
    }

    [Fact]
    public void MarkWon_WhenAlreadyLost_ThrowsDomainException()
    {
        var opportunity = CreateOpportunity();
        opportunity.MarkLost();

        Assert.Throws<DomainException>(() => opportunity.MarkWon());
    }

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var opportunity = CreateOpportunity();

        opportunity.Update("Bigger deal", 75000m, new DateOnly(2026, 12, 1));

        Assert.Equal("Bigger deal", opportunity.Title);
        Assert.Equal(75000m, opportunity.EstimatedValue);
    }

    [Fact]
    public void Update_AfterClosed_StillAllowed()
    {
        var opportunity = CreateOpportunity();
        opportunity.MarkWon();

        opportunity.Update("Renamed", 60000m, null);

        Assert.Equal("Renamed", opportunity.Title);
    }

    [Fact]
    public void Update_WithNegativeValue_ThrowsDomainException()
    {
        var opportunity = CreateOpportunity();

        Assert.Throws<DomainException>(() => opportunity.Update("Deal", -1m, null));
    }

    [Fact]
    public void Create_WithNoOwner_LeavesOwnerIdNull()
    {
        var opportunity = CreateOpportunity();

        Assert.Null(opportunity.OwnerId);
    }

    [Fact]
    public void Create_WithOwner_SetsOwnerId()
    {
        var ownerId = Guid.NewGuid();

        var opportunity = Opportunity.Create(Guid.NewGuid(), Guid.NewGuid(), "Deal", 1000m, null, ownerId);

        Assert.Equal(ownerId, opportunity.OwnerId);
    }

    [Fact]
    public void Reassign_ChangesOwnerId()
    {
        var opportunity = CreateOpportunity();
        var newOwnerId = Guid.NewGuid();

        opportunity.Reassign(newOwnerId);

        Assert.Equal(newOwnerId, opportunity.OwnerId);
    }

    [Fact]
    public void Reassign_WithNull_UnassignsTheOpportunity()
    {
        var opportunity = Opportunity.Create(Guid.NewGuid(), Guid.NewGuid(), "Deal", 1000m, null, Guid.NewGuid());

        opportunity.Reassign(null);

        Assert.Null(opportunity.OwnerId);
    }
}
