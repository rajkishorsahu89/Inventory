using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.GetPriorEmployerIncomesForEmployee;

public class GetPriorEmployerIncomesForEmployeeQueryHandler : IRequestHandler<GetPriorEmployerIncomesForEmployeeQuery, IReadOnlyList<PriorEmployerIncomeDto>>
{
    private readonly IPriorEmployerIncomeReadService _readService;

    public GetPriorEmployerIncomesForEmployeeQueryHandler(IPriorEmployerIncomeReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<PriorEmployerIncomeDto>> Handle(GetPriorEmployerIncomesForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployeeAndFinancialYear(request.EmployeeId, request.FinancialYearStartYear, cancellationToken);
}
