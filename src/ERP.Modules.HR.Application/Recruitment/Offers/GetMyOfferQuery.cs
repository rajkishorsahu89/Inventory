using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public record GetMyOfferQuery(Guid JobApplicationId, Guid CandidateId) : IRequest<OfferDto?>;
