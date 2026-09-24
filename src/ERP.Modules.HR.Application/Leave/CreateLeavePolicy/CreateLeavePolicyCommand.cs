using MediatR;

namespace ERP.Modules.HR.Application.Leave.CreateLeavePolicy;

public record CreateLeavePolicyCommand(string Code, string Name, int AnnualDays, int CarryForwardLimit = 0) : IRequest<Guid>;
