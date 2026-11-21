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

    // Null means unassigned — a real, useful state for a lead nobody has claimed
    // yet (e.g. one that came in before this field existed, or one deliberately
    // left in a shared pool), not an error condition. Set to the creator by
    // default (see CreateLeadCommandHandler) but reassignable at any time via
    // Reassign, independent of Status — who owns a lead and how far along it is
    // are orthogonal, unlike Update which the class comment already blocks once
    // Converted.
    public Guid? OwnerId { get; private set; }
    public DateTime? FollowUpAt { get; private set; }

    // Optional free-text campaign / UTM source that brought in this lead —
    // e.g. "Google Ads - Q4 2026", "Trade Show Mumbai", "Partner: Infosys".
    // Carried forward when the lead converts to a Contact/Opportunity so
    // sales reports can attribute won revenue back to the originating campaign.
    public string? CampaignName { get; private set; }

    private Lead()
    {
        // EF Core
    }

    public static Lead Create(
        Guid tenantId, string firstName, string lastName, string company, string email, string? phone, LeadSource source,
        Guid? ownerId = null, string? campaignName = null)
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
            CreatedAt = DateTime.UtcNow,
            OwnerId = ownerId,
            CampaignName = string.IsNullOrWhiteSpace(campaignName) ? null : campaignName.Trim()
        };
    }

    public void Reassign(Guid? newOwnerId) => OwnerId = newOwnerId;

    // Core contact details only — Status stays under MarkContacted/Qualify/
    // Disqualify/MarkConverted, not editable directly here. Blocked once
    // Converted: per the class comment, a converted lead is a historical record
    // from that point on (the real, current data now lives on the Contact it
    // produced).
    public void Update(string firstName, string lastName, string company, string email, string? phone, LeadSource source, string? campaignName = null)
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
        CampaignName = string.IsNullOrWhiteSpace(campaignName) ? null : campaignName.Trim();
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

    public void SetFollowUp(DateTime? followUpAt) => FollowUpAt = followUpAt;

    public void MarkConverted()
    {
        if (Status != LeadStatus.Qualified)
            throw new DomainException("Only a qualified lead can be converted.");

        Status = LeadStatus.Converted;
    }
}
