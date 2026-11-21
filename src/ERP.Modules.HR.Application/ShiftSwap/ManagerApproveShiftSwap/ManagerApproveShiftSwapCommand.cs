using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.ManagerApproveShiftSwap;

public record ManagerApproveShiftSwapCommand(Guid RequestId) : IRequest;
