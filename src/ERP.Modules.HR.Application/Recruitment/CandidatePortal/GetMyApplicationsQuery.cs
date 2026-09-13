using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

// Deliberately not JobApplicationDto — that carries the recruiter's private
// internal Notes, which must never be shown back to the candidate it's about.
public record MyApplicationDto(Guid Id, string JobPostingTitle, string Stage, DateTimeOffset AppliedAt);

public record GetMyApplicationsQuery : IRequest<IReadOnlyList<MyApplicationDto>>;
