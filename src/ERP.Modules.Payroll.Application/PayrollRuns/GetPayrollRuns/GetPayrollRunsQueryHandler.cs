using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRuns;

public class GetPayrollRunsQueryHandler : IRequestHandler<GetPayrollRunsQuery, IReadOnlyList<PayrollRunSummaryDto>>
{
    private readonly IPayrollRunReadService _payrollRunReadService;

    public GetPayrollRunsQueryHandler(IPayrollRunReadService payrollRunReadService)
    {
        _payrollRunReadService = payrollRunReadService;
    }

    public Task<IReadOnlyList<PayrollRunSummaryDto>> Handle(GetPayrollRunsQuery request, CancellationToken cancellationToken)
        => _payrollRunReadService.GetAll(cancellationToken);
}
