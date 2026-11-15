using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Contacts;

// A real person at a real company you have (or are building) a relationship with —
// either created directly, or produced by converting a qualified Lead (LeadId traces
// that lineage; null for a contact added by hand).
public class Contact : Entity
{
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string? Phone { get; private set; }
    public string CompanyName { get; private set; } = null!;
    public Guid? LeadId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Soft state, not a hard delete — an Opportunity can reference a Contact
    // (Opportunity.ContactId), so removing the row outright would orphan any deal
    // tied to this person. Same "Deactivate/Activate, never delete" shape as
    // InsurancePlan and JobPosting's Close/Reopen.
    public bool IsActive { get; private set; }
    public DateTime? FollowUpAt { get; private set; }

    private Contact()
    {
        // EF Core
    }

    public static Contact Create(
        Guid tenantId, string firstName, string lastName, string email, string? phone, string companyName, Guid? leadId)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("First and last name are required.");
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email is required.");

        return new Contact
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = phone,
            CompanyName = companyName,
            LeadId = leadId,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };
    }

    public void Update(string firstName, string lastName, string email, string? phone, string companyName)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("First and last name are required.");
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email is required.");

        FirstName = firstName;
        LastName = lastName;
        Email = email;
        Phone = phone;
        CompanyName = companyName;
    }

    public void SetFollowUp(DateTime? followUpAt) => FollowUpAt = followUpAt;

    public void Deactivate()
    {
        if (!IsActive)
            throw new DomainException("This contact is already inactive.");

        IsActive = false;
    }

    public void Activate()
    {
        if (IsActive)
            throw new DomainException("This contact is already active.");

        IsActive = true;
    }
}
