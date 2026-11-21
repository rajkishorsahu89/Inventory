using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.PeerApproveShiftSwap;

public record PeerApproveShiftSwapCommand(Guid RequestId) : IRequest;
