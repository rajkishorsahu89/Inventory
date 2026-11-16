using MediatR;

namespace ERP.Modules.Crm.Application.FollowUps.GetOverdueFollowUpCount;

public record GetOverdueFollowUpCountQuery() : IRequest<int>;

public class GetOverdueFollowUpCountQueryHandler : IRequestHandler<GetOverdueFollowUpCountQuery, int>
{
    private readonly IFollowUpReadService _service;

    public GetOverdueFollowUpCountQueryHandler(IFollowUpReadService service) => _service = service;

    public Task<int> Handle(GetOverdueFollowUpCountQuery request, CancellationToken cancellationToken)
        => _service.GetOverdueCount(cancellationToken);
}
