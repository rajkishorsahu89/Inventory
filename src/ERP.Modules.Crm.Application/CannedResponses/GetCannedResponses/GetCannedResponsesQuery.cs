using MediatR;

namespace ERP.Modules.Crm.Application.CannedResponses.GetCannedResponses;

public record GetCannedResponsesQuery(string? Channel = null) : IRequest<IReadOnlyList<CannedResponseDto>>;
