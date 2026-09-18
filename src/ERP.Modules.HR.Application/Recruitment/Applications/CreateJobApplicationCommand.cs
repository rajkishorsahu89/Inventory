using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public record CreateJobApplicationCommand(Guid JobPostingId, Guid CandidateId, string? Source, string? SourceDetail) : IRequest<Guid>;
