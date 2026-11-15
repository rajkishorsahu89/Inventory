using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.SendBroadcast;

public record SendBroadcastCommand(Guid BroadcastId) : IRequest;
