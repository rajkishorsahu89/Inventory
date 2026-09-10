using MediatR;

namespace ERP.Modules.HR.Application.Employees.PriorEmployment;

public class GetPriorEmploymentQueryHandler : IRequestHandler<GetPriorEmploymentQuery, IReadOnlyList<PriorEmploymentDto>>
{
    private readonly IPriorEmploymentReadService _readService;

    public GetPriorEmploymentQueryHandler(IPriorEmploymentReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<PriorEmploymentDto>> Handle(GetPriorEmploymentQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
