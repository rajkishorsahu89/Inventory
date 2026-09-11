using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public record CloseJobPostingCommand(Guid Id) : IRequest;
