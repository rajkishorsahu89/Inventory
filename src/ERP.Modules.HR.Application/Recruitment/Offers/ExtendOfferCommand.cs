using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public record ExtendOfferCommand(
    Guid JobApplicationId,
    decimal OfferedCtc,
    DateOnly? ProposedStartDate,
    string? Notes,
    decimal? BasicMonthly = null,
    decimal? HraMonthly = null,
    decimal? SpecialAllowanceMonthly = null,
    decimal? LtaMonthly = null,
    decimal? MobileMonthly = null,
    decimal? PetrolMonthly = null,
    decimal? DriverMonthly = null,
    decimal? ProfessionalImprovementMonthly = null,
    decimal? InternetMonthly = null) : IRequest<Guid>;
