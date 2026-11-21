using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.GetShiftSwapRequests;

public record GetShiftSwapRequestsQuery(Guid? EmployeeId = null, bool ManagerView = false)
    : IRequest<IReadOnlyList<ShiftSwapRequestDto>>;
