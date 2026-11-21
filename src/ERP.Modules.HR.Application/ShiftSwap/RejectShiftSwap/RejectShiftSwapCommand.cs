using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.RejectShiftSwap;

public record RejectShiftSwapCommand(Guid RequestId, string? Reason) : IRequest;
