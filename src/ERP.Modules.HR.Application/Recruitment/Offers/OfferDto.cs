namespace ERP.Modules.HR.Application.Recruitment.Offers;

public record OfferDto(
    Guid Id,
    Guid JobApplicationId,
    decimal OfferedCtc,
    DateOnly? ProposedStartDate,
    string? Notes,
    string Status,
    DateTimeOffset ExtendedAt,
    DateTimeOffset? RespondedAt,
    string? DeclineReason,
    string? OfferLetterFileName,
    decimal? BasicMonthly = null,
    decimal? HraMonthly = null,
    decimal? SpecialAllowanceMonthly = null,
    decimal? LtaMonthly = null,
    decimal? MobileMonthly = null,
    decimal? PetrolMonthly = null,
    decimal? DriverMonthly = null,
    decimal? ProfessionalImprovementMonthly = null,
    decimal? InternetMonthly = null);
