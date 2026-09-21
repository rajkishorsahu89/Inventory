using ERP.Modules.HR.Application.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeavePolicies;

public record GetLeavePoliciesQuery : IRequest<IReadOnlyList<LeavePolicyDto>>;
