using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public record ReopenJobPostingCommand(Guid Id) : IRequest;
