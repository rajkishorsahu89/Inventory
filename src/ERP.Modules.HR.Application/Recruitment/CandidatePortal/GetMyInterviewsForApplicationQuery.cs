using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public record GetMyInterviewsForApplicationQuery(Guid ApplicationId, Guid CandidateId) : IRequest<IReadOnlyList<CandidateInterviewDto>>;
