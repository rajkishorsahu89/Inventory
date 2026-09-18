using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public record AcceptOfferCommand(Guid JobApplicationId, Guid CandidateId) : IRequest;
