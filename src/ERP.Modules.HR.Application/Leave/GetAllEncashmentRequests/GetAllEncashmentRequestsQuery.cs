using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetAllEncashmentRequests;

public record GetAllEncashmentRequestsQuery : IRequest<IReadOnlyList<EncashmentRequestDto>>;
