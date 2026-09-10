using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Contacts;

namespace ERP.Modules.Crm.Domain.Tests;

public class ContactTests
{
    [Fact]
    public void Create_WithValidData_Succeeds()
    {
        var contact = Contact.Create(Guid.NewGuid(), "Ada", "Lovelace", "ada@example.com", "555-1234", "Analytical Engines Inc", null);

        Assert.Equal("Ada", contact.FirstName);
        Assert.Null(contact.LeadId);
    }

    [Fact]
    public void Create_WithEmptyLastName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Contact.Create(Guid.NewGuid(), "Ada", "", "ada@example.com", null, "Co", null));

    [Fact]
    public void Create_WithLeadId_RetainsLineage()
    {
        var leadId = Guid.NewGuid();

        var contact = Contact.Create(Guid.NewGuid(), "Ada", "Lovelace", "ada@example.com", null, "Co", leadId);

        Assert.Equal(leadId, contact.LeadId);
    }

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var contact = Contact.Create(Guid.NewGuid(), "Ada", "Lovelace", "ada@example.com", "555-1234", "Analytical Engines Inc", null);

        contact.Update("Grace", "Hopper", "grace@example.com", "555-9999", "Compilers Inc");

        Assert.Equal("Grace", contact.FirstName);
        Assert.Equal("Compilers Inc", contact.CompanyName);
    }

    [Fact]
    public void Update_WithEmptyEmail_ThrowsDomainException()
    {
        var contact = Contact.Create(Guid.NewGuid(), "Ada", "Lovelace", "ada@example.com", null, "Co", null);

        Assert.Throws<DomainException>(() => contact.Update("Ada", "Lovelace", "", null, "Co"));
    }
}
