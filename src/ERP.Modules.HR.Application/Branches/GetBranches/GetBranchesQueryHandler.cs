using MediatR;

namespace ERP.Modules.HR.Application.Branches.GetBranches;

public class GetBranchesQueryHandler : IRequestHandler<GetBranchesQuery, IReadOnlyList<BranchDto>>
{
    private readonly IBranchReadService _branchReadService;

    public GetBranchesQueryHandler(IBranchReadService branchReadService)
    {
        _branchReadService = branchReadService;
    }

    public Task<IReadOnlyList<BranchDto>> Handle(GetBranchesQuery request, CancellationToken cancellationToken)
        => _branchReadService.GetAll(cancellationToken);
}
