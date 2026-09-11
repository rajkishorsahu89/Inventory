using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public record GetJobPostingsQuery : IRequest<IReadOnlyList<JobPostingDto>>;
