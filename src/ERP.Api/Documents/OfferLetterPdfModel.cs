namespace ERP.Api.Documents;

public record OfferLetterPdfModel(
    string OrganisationName,
    string CandidateName,
    string CandidateEmail,
    string JobPostingTitle,
    decimal OfferedCtc,
    DateOnly? ProposedStartDate,
    string? Notes,
    string Status,
    DateTimeOffset ExtendedAt,
    decimal? BasicMonthly = null,
    decimal? HraMonthly = null,
    decimal? SpecialAllowanceMonthly = null,
    decimal? LtaMonthly = null,
    decimal? MobileMonthly = null,
    decimal? PetrolMonthly = null,
    decimal? DriverMonthly = null,
    decimal? ProfessionalImprovementMonthly = null,
    decimal? InternetMonthly = null);
