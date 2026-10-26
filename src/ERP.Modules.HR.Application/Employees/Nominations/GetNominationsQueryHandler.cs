using MediatR;

namespace ERP.Modules.HR.Application.Employees.Nominations;

public class GetNominationsQueryHandler : IRequestHandler<GetNominationsQuery, IReadOnlyList<EmployeeNominationDto>>
{
    private readonly IEmployeeNominationReadService _readService;

    public GetNominationsQueryHandler(IEmployeeNominationReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EmployeeNominationDto>> Handle(GetNominationsQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
