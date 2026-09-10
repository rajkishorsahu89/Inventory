using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Leads;

// A prospect that hasn't yet become a real customer relationship — the CRM funnel
// starts here. Qualify/Disqualify are judgment calls a salesperson makes; Convert is
// the one-way step that turns a Lead into a real Contact + Opportunity (§ ConvertLead
// handler), after which the Lead itself is just a historical record.
public class Lead : Entity
{
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Company { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string? Phone { get; private set; }
    public LeadSource Source { get; private set; }
    public LeadStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Lead()
    {
        // EF Core
    }

    public static Lead Create(
        Guid tenantId, string firstName, string lastName, string company, string email, string? phone, LeadSource source)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("First and last name are required.");
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email is required.");

        return new Lead
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FirstName = firstName,
            LastName = lastName,
            Company = company,
            Email = email,
            Phone = phone,
            Source = source,
            Status = LeadStatus.New,
            CreatedAt = DateTime.UtcNow
        };
    }

    // Core contact details only — Status stays under MarkContacted/Qualify/
    // Disqualify/MarkConverted, not editable directly here. Blocked once
    // Converted: per the class comment, a converted lead is a historical record
    // from that point on (the real, current data now lives on the Contact it
    // produced).
    public void Update(string firstName, string lastName, string company, string email, string? phone, LeadSource source)
    {
        if (Status == LeadStatus.Converted)
            throw new DomainException("Cannot edit a lead that has already been converted.");
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("First and last name are required.");
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email is required.");

        FirstName = firstName;
        LastName = lastName;
        Company = company;
        Email = email;
        Phone = phone;
        Source = source;
    }

    public void MarkContacted()
    {
        if (Status is not (LeadStatus.New or LeadStatus.Contacted))
            throw new DomainException($"Cannot mark a lead as contacted from status '{Status}'.");

        Status = LeadStatus.Contacted;
    }

    public void Qualify()
    {
        if (Status is LeadStatus.Converted or LeadStatus.Unqualified)
            throw new DomainException($"Cannot qualify a lead in status '{Status}'.");

        Status = LeadStatus.Qualified;
    }

    public void Disqualify()
    {
        if (Status == LeadStatus.Converted)
            throw new DomainException("Cannot disqualify a lead that has already been converted.");

        Status = LeadStatus.Unqualified;
    }

    public void MarkConverted()
    {
        if (Status != LeadStatus.Qualified)
            throw new DomainException("Only a qualified lead can be converted.");

        Status = LeadStatus.Converted;
    }
}
