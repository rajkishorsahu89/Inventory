using MediatR;

namespace ERP.Modules.HR.Application.Branches.GetBranches;

public record GetBranchesQuery : IRequest<IReadOnlyList<BranchDto>>;
