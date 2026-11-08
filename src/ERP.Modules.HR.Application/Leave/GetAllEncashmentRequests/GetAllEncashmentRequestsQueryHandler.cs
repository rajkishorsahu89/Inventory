using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetAllEncashmentRequests;

public class GetAllEncashmentRequestsQueryHandler
    : IRequestHandler<GetAllEncashmentRequestsQuery, IReadOnlyList<EncashmentRequestDto>>
{
    private readonly ILeaveEncashmentRequestRepository _repo;
    private readonly IEmployeeReadService _employeeReadService;

    public GetAllEncashmentRequestsQueryHandler(
        ILeaveEncashmentRequestRepository repo,
        IEmployeeReadService employeeReadService)
    {
        _repo = repo;
        _employeeReadService = employeeReadService;
    }

    public async Task<IReadOnlyList<EncashmentRequestDto>> Handle(
        GetAllEncashmentRequestsQuery request, CancellationToken cancellationToken)
    {
        var requests = await _repo.GetAll(cancellationToken);
        var employeeIds = requests.Select(r => r.EmployeeId).ToHashSet();
        var allEmployees = await _employeeReadService.GetAll(cancellationToken);
        var nameMap = allEmployees
            .Where(e => employeeIds.Contains(e.Id))
            .ToDictionary(
            e => e.Id,
            e => $"{e.FirstName} {e.LastName}");

        return requests.Select(r => new EncashmentRequestDto(
            r.Id,
            r.EmployeeId,
            nameMap.GetValueOrDefault(r.EmployeeId, "Unknown"),
            r.LeaveType,
            r.Days,
            r.Status.ToString(),
            r.RequestedAt,
            r.ProcessedAt)).ToList();
    }
}
