using MediatR;

namespace ERP.Modules.HR.Application.Branches.CreateBranch;

public record CreateBranchCommand(string Name, double? Latitude, double? Longitude) : IRequest<Guid>;
