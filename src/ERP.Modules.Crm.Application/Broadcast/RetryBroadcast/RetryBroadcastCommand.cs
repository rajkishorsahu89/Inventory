using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.RetryBroadcast;

public record RetryBroadcastCommand(Guid BroadcastId) : IRequest;
