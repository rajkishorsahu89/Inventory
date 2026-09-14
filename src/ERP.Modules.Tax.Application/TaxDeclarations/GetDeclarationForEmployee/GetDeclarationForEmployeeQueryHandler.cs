using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.GetDeclarationForEmployee;

public class GetDeclarationForEmployeeQueryHandler : IRequestHandler<GetDeclarationForEmployeeQuery, EmployeeTaxDeclarationDto?>
{
    private readonly IEmployeeTaxDeclarationReadService _readService;

    public GetDeclarationForEmployeeQueryHandler(IEmployeeTaxDeclarationReadService readService)
    {
        _readService = readService;
    }

    public Task<EmployeeTaxDeclarationDto?> Handle(GetDeclarationForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployeeAndFinancialYear(request.EmployeeId, request.FinancialYearStartYear, cancellationToken);
}
