using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public record GetOfferForApplicationQuery(Guid JobApplicationId) : IRequest<OfferDto?>;
