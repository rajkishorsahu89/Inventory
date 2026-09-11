using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public record AdvanceApplicationStageCommand(Guid Id, string Stage, string? Notes) : IRequest;
