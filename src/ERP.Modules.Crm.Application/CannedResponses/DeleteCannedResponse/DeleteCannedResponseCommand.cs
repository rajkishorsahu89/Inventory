using MediatR;

namespace ERP.Modules.Crm.Application.CannedResponses.DeleteCannedResponse;

public record DeleteCannedResponseCommand(Guid Id) : IRequest;
