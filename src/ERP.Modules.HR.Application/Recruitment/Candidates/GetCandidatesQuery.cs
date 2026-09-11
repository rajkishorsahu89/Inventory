using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public record GetCandidatesQuery : IRequest<IReadOnlyList<CandidateDto>>;
