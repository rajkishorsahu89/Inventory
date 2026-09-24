using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCase;

public class GetEmployeeCaseQueryHandler : IRequestHandler<GetEmployeeCaseQuery, EmployeeCaseDto?>
{
    private readonly IEmployeeCaseReadService _readService;

    public GetEmployeeCaseQueryHandler(IEmployeeCaseReadService readService)
    {
        _readService = readService;
    }

    public Task<EmployeeCaseDto?> Handle(GetEmployeeCaseQuery request, CancellationToken cancellationToken)
        => _readService.GetById(request.Id, cancellationToken);
}
