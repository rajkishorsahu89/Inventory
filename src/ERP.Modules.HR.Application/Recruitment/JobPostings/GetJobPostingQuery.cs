using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public record GetJobPostingQuery(Guid Id) : IRequest<JobPostingDto?>;
