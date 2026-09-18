using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public record ExtendOfferCommand(Guid JobApplicationId, decimal OfferedCtc, DateOnly? ProposedStartDate, string? Notes) : IRequest<Guid>;
