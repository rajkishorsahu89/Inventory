using MediatR;

namespace ERP.Modules.HR.Application.Branches.UpdateBranch;

public record UpdateBranchCommand(Guid BranchId, string Name, double? Latitude, double? Longitude) : IRequest;
