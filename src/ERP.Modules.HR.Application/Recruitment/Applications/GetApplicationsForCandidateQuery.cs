using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public record GetApplicationsForCandidateQuery(Guid CandidateId) : IRequest<IReadOnlyList<JobApplicationDto>>;
