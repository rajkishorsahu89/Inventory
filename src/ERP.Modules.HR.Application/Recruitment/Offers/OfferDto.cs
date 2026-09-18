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
    string? DeclineReason);
