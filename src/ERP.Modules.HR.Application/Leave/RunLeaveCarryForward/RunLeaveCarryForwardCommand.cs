using MediatR;

namespace ERP.Modules.HR.Application.Leave.RunLeaveCarryForward;

public record RunLeaveCarryForwardCommand(int Year) : IRequest;
