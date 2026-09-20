using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCasesForEmployee;

public class GetEmployeeCasesForEmployeeQueryHandler : IRequestHandler<GetEmployeeCasesForEmployeeQuery, IReadOnlyList<EmployeeCaseDto>>
{
    private readonly IEmployeeCaseReadService _readService;

    public GetEmployeeCasesForEmployeeQueryHandler(IEmployeeCaseReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EmployeeCaseDto>> Handle(GetEmployeeCasesForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
