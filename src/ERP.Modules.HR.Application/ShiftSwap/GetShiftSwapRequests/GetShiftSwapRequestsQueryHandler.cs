using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Domain.ShiftSwap;
using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.GetShiftSwapRequests;

public class GetShiftSwapRequestsQueryHandler
    : IRequestHandler<GetShiftSwapRequestsQuery, IReadOnlyList<ShiftSwapRequestDto>>
{
    private readonly IShiftSwapRequestRepository _repository;
    private readonly IEmployeeReadService _employeeReadService;

    public GetShiftSwapRequestsQueryHandler(
        IShiftSwapRequestRepository repository,
        IEmployeeReadService employeeReadService)
    {
        _repository = repository;
        _employeeReadService = employeeReadService;
    }

    public async Task<IReadOnlyList<ShiftSwapRequestDto>> Handle(
        GetShiftSwapRequestsQuery request, CancellationToken cancellationToken)
    {
        var swaps = request.ManagerView
            ? await _repository.GetPendingManagerApprovalAsync(cancellationToken)
            : request.EmployeeId.HasValue
                ? await _repository.GetForEmployeeAsync(request.EmployeeId.Value, cancellationToken)
                : await _repository.GetPendingManagerApprovalAsync(cancellationToken);

        var employees = (await _employeeReadService.GetAll(cancellationToken))
            .ToDictionary(e => e.Id, e => $"{e.FirstName} {e.LastName}");

        return swaps.Select(s => new ShiftSwapRequestDto(
            s.Id,
            s.RequestingEmployeeId,
            employees.GetValueOrDefault(s.RequestingEmployeeId, "Unknown"),
            s.TargetEmployeeId,
            employees.GetValueOrDefault(s.TargetEmployeeId, "Unknown"),
            s.RequestingDate,
            s.TargetDate,
            s.Note,
            s.Status.ToString(),
            s.CreatedAt,
            s.PeerApprovedAt,
            s.ResolvedAt,
            s.RejectionReason)).ToList();
    }
}
