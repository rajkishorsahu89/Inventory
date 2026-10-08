using MediatR;

namespace ERP.Modules.Crm.Application.CannedResponses.SaveCannedResponse;

public record SaveCannedResponseCommand(Guid? Id, string Title, string Body, string? Channel) : IRequest<CannedResponseDto>;
