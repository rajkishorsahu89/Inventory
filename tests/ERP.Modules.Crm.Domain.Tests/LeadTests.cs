using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Leads;

namespace ERP.Modules.Crm.Domain.Tests;

public class LeadTests
{
    private static Lead CreateLead()
        => Lead.Create(Guid.NewGuid(), "Ada", "Lovelace", "Analytical Engines Inc", "ada@example.com", "555-1234", LeadSource.Website);

    [Fact]
    public void Create_SetsStatusToNew()
    {
        var lead = CreateLead();

        Assert.Equal(LeadStatus.New, lead.Status);
    }

    [Fact]
    public void Create_WithEmptyEmail_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Lead.Create(Guid.NewGuid(), "Ada", "Lovelace", "Co", "", null, LeadSource.Other));

    [Fact]
    public void MarkContacted_FromNew_SetsStatusToContacted()
    {
        var lead = CreateLead();

        lead.MarkContacted();

        Assert.Equal(LeadStatus.Contacted, lead.Status);
    }

    [Fact]
    public void Qualify_FromNew_SetsStatusToQualified()
    {
        var lead = CreateLead();

        lead.Qualify();

        Assert.Equal(LeadStatus.Qualified, lead.Status);
    }

    [Fact]
    public void Qualify_WhenUnqualified_ThrowsDomainException()
    {
        var lead = CreateLead();
        lead.Disqualify();

        Assert.Throws<DomainException>(() => lead.Qualify());
    }

    [Fact]
    public void Disqualify_WhenConverted_ThrowsDomainException()
    {
        var lead = CreateLead();
        lead.Qualify();
        lead.MarkConverted();

        Assert.Throws<DomainException>(() => lead.Disqualify());
    }

    [Fact]
    public void MarkConverted_WhenNotQualified_ThrowsDomainException()
    {
        var lead = CreateLead();

        Assert.Throws<DomainException>(() => lead.MarkConverted());
    }

    [Fact]
    public void MarkConverted_WhenQualified_SetsStatusToConverted()
    {
        var lead = CreateLead();
        lead.Qualify();

        lead.MarkConverted();

        Assert.Equal(LeadStatus.Converted, lead.Status);
    }

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var lead = CreateLead();

        lead.Update("Grace", "Hopper", "Compilers Inc", "grace@example.com", "555-9999", LeadSource.Referral);

        Assert.Equal("Grace", lead.FirstName);
        Assert.Equal("Compilers Inc", lead.Company);
        Assert.Equal(LeadSource.Referral, lead.Source);
    }

    [Fact]
    public void Update_WhenConverted_ThrowsDomainException()
    {
        var lead = CreateLead();
        lead.Qualify();
        lead.MarkConverted();

        Assert.Throws<DomainException>(() => lead.Update("Grace", "Hopper", "Co", "grace@example.com", null, LeadSource.Referral));
    }

    [Fact]
    public void Create_WithNoOwner_LeavesOwnerIdNull()
    {
        var lead = CreateLead();

        Assert.Null(lead.OwnerId);
    }

    [Fact]
    public void Create_WithOwner_SetsOwnerId()
    {
        var ownerId = Guid.NewGuid();

        var lead = Lead.Create(Guid.NewGuid(), "Ada", "Lovelace", "Co", "ada@example.com", null, LeadSource.Website, ownerId);

        Assert.Equal(ownerId, lead.OwnerId);
    }

    [Fact]
    public void Reassign_ChangesOwnerId()
    {
        var lead = CreateLead();
        var newOwnerId = Guid.NewGuid();

        lead.Reassign(newOwnerId);

        Assert.Equal(newOwnerId, lead.OwnerId);
    }

    [Fact]
    public void Reassign_WithNull_UnassignsTheLead()
    {
        var lead = Lead.Create(Guid.NewGuid(), "Ada", "Lovelace", "Co", "ada@example.com", null, LeadSource.Website, Guid.NewGuid());

        lead.Reassign(null);

        Assert.Null(lead.OwnerId);
    }

    [Fact]
    public void Reassign_AfterConverted_StillAllowed()
    {
        var lead = CreateLead();
        lead.Qualify();
        lead.MarkConverted();
        var newOwnerId = Guid.NewGuid();

        lead.Reassign(newOwnerId);

        Assert.Equal(newOwnerId, lead.OwnerId);
    }
}
