using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public record GetApplicationsForPostingQuery(Guid JobPostingId) : IRequest<IReadOnlyList<JobApplicationDto>>;
