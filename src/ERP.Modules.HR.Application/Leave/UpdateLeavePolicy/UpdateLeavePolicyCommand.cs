using MediatR;

namespace ERP.Modules.HR.Application.Leave.UpdateLeavePolicy;

public record UpdateLeavePolicyCommand(Guid Id, string Name, int AnnualDays, bool IsActive) : IRequest;
