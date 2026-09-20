using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCases;

public class GetEmployeeCasesQueryHandler : IRequestHandler<GetEmployeeCasesQuery, IReadOnlyList<EmployeeCaseDto>>
{
    private readonly IEmployeeCaseReadService _readService;

    public GetEmployeeCasesQueryHandler(IEmployeeCaseReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EmployeeCaseDto>> Handle(GetEmployeeCasesQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
