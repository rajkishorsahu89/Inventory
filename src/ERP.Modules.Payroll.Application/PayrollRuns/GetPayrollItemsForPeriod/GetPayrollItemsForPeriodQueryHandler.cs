using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForPeriod;

public class GetPayrollItemsForPeriodQueryHandler
    : IRequestHandler<GetPayrollItemsForPeriodQuery, IReadOnlyList<PayrollItemPfMonthDto>>
{
    private readonly IPayrollRunRepository _payrollRunRepository;

    public GetPayrollItemsForPeriodQueryHandler(IPayrollRunRepository payrollRunRepository)
    {
        _payrollRunRepository = payrollRunRepository;
    }

    public Task<IReadOnlyList<PayrollItemPfMonthDto>> Handle(GetPayrollItemsForPeriodQuery request, CancellationToken cancellationToken)
        => _payrollRunRepository.GetCompletedItemsForPeriod(request.PayPeriodMonth, request.PayPeriodYear, cancellationToken);
}
