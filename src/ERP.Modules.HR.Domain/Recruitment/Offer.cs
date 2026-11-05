using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Recruitment;

// One offer per JobApplication — extended alongside JobApplication.AdvanceStage
// moving it to the Offer stage (see ExtendOfferCommandHandler), so there's no
// separate "is this application at the Offer stage" check here; the application
// being at Offer necessarily means an Offer row exists. Accepting or declining
// does NOT itself hire or reject the application — those stay HR's own explicit
// actions (JobApplication.Hire/Reject), so there's a deliberate gap between
// "candidate said yes" and "HR actually onboards them."
public class Offer : Entity
{
    public Guid JobApplicationId { get; private set; }
    public decimal OfferedCtc { get; private set; }
    public DateOnly? ProposedStartDate { get; private set; }
    public string? Notes { get; private set; }
    public OfferStatus Status { get; private set; }
    public DateTimeOffset ExtendedAt { get; private set; }
    public DateTimeOffset? RespondedAt { get; private set; }
    public string? DeclineReason { get; private set; }
    public string? OfferLetterStorageKey { get; private set; }
    public string? OfferLetterFileName { get; private set; }
    public decimal? BasicMonthly { get; private set; }
    public decimal? HraMonthly { get; private set; }
    public decimal? SpecialAllowanceMonthly { get; private set; }
    public decimal? LtaMonthly { get; private set; }
    public decimal? MobileMonthly { get; private set; }
    public decimal? PetrolMonthly { get; private set; }
    public decimal? DriverMonthly { get; private set; }
    public decimal? ProfessionalImprovementMonthly { get; private set; }
    public decimal? InternetMonthly { get; private set; }

    private Offer()
    {
        // EF Core
    }

    public static Offer Extend(
        Guid tenantId,
        Guid jobApplicationId,
        decimal offeredCtc,
        DateOnly? proposedStartDate,
        string? notes,
        decimal? basicMonthly = null,
        decimal? hraMonthly = null,
        decimal? specialAllowanceMonthly = null,
        decimal? ltaMonthly = null,
        decimal? mobileMonthly = null,
        decimal? petrolMonthly = null,
        decimal? driverMonthly = null,
        decimal? professionalImprovementMonthly = null,
        decimal? internetMonthly = null)
    {
        if (offeredCtc <= 0)
            throw new DomainException("Offered CTC must be greater than zero.");

        return new Offer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            JobApplicationId = jobApplicationId,
            OfferedCtc = offeredCtc,
            ProposedStartDate = proposedStartDate,
            Notes = notes,
            Status = OfferStatus.Pending,
            ExtendedAt = DateTimeOffset.UtcNow,
            BasicMonthly = basicMonthly,
            HraMonthly = hraMonthly,
            SpecialAllowanceMonthly = specialAllowanceMonthly,
            LtaMonthly = ltaMonthly,
            MobileMonthly = mobileMonthly,
            PetrolMonthly = petrolMonthly,
            DriverMonthly = driverMonthly,
            ProfessionalImprovementMonthly = professionalImprovementMonthly,
            InternetMonthly = internetMonthly,
        };
    }

    public void Accept()
    {
        if (Status != OfferStatus.Pending)
            throw new DomainException($"This offer has already been {Status.ToString().ToLowerInvariant()}.");

        Status = OfferStatus.Accepted;
        RespondedAt = DateTimeOffset.UtcNow;
    }

    public void AttachLetter(string storageKey, string fileName)
    {
        OfferLetterStorageKey = storageKey;
        OfferLetterFileName = fileName;
    }

    public void Decline(string? reason)
    {
        if (Status != OfferStatus.Pending)
            throw new DomainException($"This offer has already been {Status.ToString().ToLowerInvariant()}.");

        Status = OfferStatus.Declined;
        DeclineReason = reason;
        RespondedAt = DateTimeOffset.UtcNow;
    }
}
