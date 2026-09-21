using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeavePolicies;

public class GetLeavePoliciesQueryHandler : IRequestHandler<GetLeavePoliciesQuery, IReadOnlyList<LeavePolicyDto>>
{
    private readonly ILeavePolicyReadService _leavePolicyReadService;

    public GetLeavePoliciesQueryHandler(ILeavePolicyReadService leavePolicyReadService)
    {
        _leavePolicyReadService = leavePolicyReadService;
    }

    public Task<IReadOnlyList<LeavePolicyDto>> Handle(GetLeavePoliciesQuery request, CancellationToken cancellationToken)
        => _leavePolicyReadService.GetAll(cancellationToken);
}
