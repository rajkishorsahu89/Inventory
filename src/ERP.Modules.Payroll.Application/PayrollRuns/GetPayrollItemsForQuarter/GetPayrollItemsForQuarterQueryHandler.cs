using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForQuarter;

public class GetPayrollItemsForQuarterQueryHandler
    : IRequestHandler<GetPayrollItemsForQuarterQuery, IReadOnlyList<PayrollItemQuarterDto>>
{
    private readonly IPayrollRunRepository _payrollRunRepository;

    public GetPayrollItemsForQuarterQueryHandler(IPayrollRunRepository payrollRunRepository)
    {
        _payrollRunRepository = payrollRunRepository;
    }

    public Task<IReadOnlyList<PayrollItemQuarterDto>> Handle(GetPayrollItemsForQuarterQuery request, CancellationToken cancellationToken)
        => _payrollRunRepository.GetCompletedItemsForQuarter(request.FinancialYearStartYear, request.Quarter, cancellationToken);
}
