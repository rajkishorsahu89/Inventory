using MediatR;

namespace ERP.Modules.HR.Application.Branches.DeleteBranch;

public record DeleteBranchCommand(Guid BranchId) : IRequest;
