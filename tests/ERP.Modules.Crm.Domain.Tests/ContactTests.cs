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
}
