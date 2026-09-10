using MediatR;

namespace ERP.Modules.HR.Application.Branches.CreateBranch;

public record CreateBranchCommand(string Name) : IRequest<Guid>;
