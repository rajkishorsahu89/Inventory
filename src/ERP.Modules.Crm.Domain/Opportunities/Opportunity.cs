using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Opportunities;

// A deal in progress against a Contact. Moves forward one stage at a time
// (Qualification -> Proposal -> Negotiation) via AdvanceStage; Won/Lost are
// explicit terminal actions from any open stage, not just the end of the line —
// a deal can fall through at any point, not only after Negotiation.
public class Opportunity : Entity
{
    private static readonly OpportunityStage[] OpenStageOrder =
    [
        OpportunityStage.Qualification, OpportunityStage.Proposal, OpportunityStage.Negotiation
    ];

    public Guid ContactId { get; private set; }
    public string Title { get; private set; } = null!;
    public decimal EstimatedValue { get; private set; }
    public OpportunityStage Stage { get; private set; }
    public DateOnly? ExpectedCloseDate { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Same "null means unassigned, reassignable independent of Stage" shape as
    // Lead.OwnerId — see that property's comment.
    public Guid? OwnerId { get; private set; }

    private Opportunity()
    {
        // EF Core
    }

    public static Opportunity Create(
        Guid tenantId, Guid contactId, string title, decimal estimatedValue, DateOnly? expectedCloseDate, Guid? ownerId = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");
        if (estimatedValue < 0)
            throw new DomainException("Estimated value cannot be negative.");

        return new Opportunity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ContactId = contactId,
            Title = title,
            EstimatedValue = estimatedValue,
            Stage = OpportunityStage.Qualification,
            ExpectedCloseDate = expectedCloseDate,
            CreatedAt = DateTime.UtcNow,
            OwnerId = ownerId
        };
    }

    public void Reassign(Guid? newOwnerId) => OwnerId = newOwnerId;

    // Informational fields only — Stage stays under AdvanceStage/MarkWon/MarkLost,
    // not editable directly here, and there's no restriction on editing a closed
    // opportunity (unlike a converted Lead, these fields stay meaningful for
    // reporting after close).
    public void Update(string title, decimal estimatedValue, DateOnly? expectedCloseDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");
        if (estimatedValue < 0)
            throw new DomainException("Estimated value cannot be negative.");

        Title = title;
        EstimatedValue = estimatedValue;
        ExpectedCloseDate = expectedCloseDate;
    }

    public void AdvanceStage()
    {
        var currentIndex = Array.IndexOf(OpenStageOrder, Stage);
        if (currentIndex < 0)
            throw new DomainException($"Cannot advance a closed opportunity (status '{Stage}').");
        if (currentIndex == OpenStageOrder.Length - 1)
            throw new DomainException("This opportunity is already at its final open stage — mark it Won or Lost instead.");

        Stage = OpenStageOrder[currentIndex + 1];
    }

    public void MarkWon()
    {
        if (Stage is OpportunityStage.Won or OpportunityStage.Lost)
            throw new DomainException($"Cannot mark a closed opportunity (status '{Stage}') as won.");

        Stage = OpportunityStage.Won;
    }

    public void MarkLost()
    {
        if (Stage is OpportunityStage.Won or OpportunityStage.Lost)
            throw new DomainException($"Cannot mark a closed opportunity (status '{Stage}') as lost.");

        Stage = OpportunityStage.Lost;
    }
}
