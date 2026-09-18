using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public record GetJobApplicationQuery(Guid Id) : IRequest<JobApplicationDto?>;
