using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForContributionPeriod;

public class GetPayrollItemsForContributionPeriodQueryHandler
    : IRequestHandler<GetPayrollItemsForContributionPeriodQuery, IReadOnlyList<PayrollItemHalfDto>>
{
    private readonly IPayrollRunRepository _payrollRunRepository;

    public GetPayrollItemsForContributionPeriodQueryHandler(IPayrollRunRepository payrollRunRepository)
    {
        _payrollRunRepository = payrollRunRepository;
    }

    public Task<IReadOnlyList<PayrollItemHalfDto>> Handle(GetPayrollItemsForContributionPeriodQuery request, CancellationToken cancellationToken)
        => _payrollRunRepository.GetCompletedItemsForContributionPeriod(request.FinancialYearStartYear, request.Half, cancellationToken);
}
