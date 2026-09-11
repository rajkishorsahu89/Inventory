using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public record RejectApplicationCommand(Guid Id, string? Reason) : IRequest;
