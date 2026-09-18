using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public record DeclineOfferCommand(Guid JobApplicationId, Guid CandidateId, string? Reason) : IRequest;
