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
    DateTimeOffset ExtendedAt);
