using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForFinancialYear;

public class GetPayrollItemsForFinancialYearQueryHandler
    : IRequestHandler<GetPayrollItemsForFinancialYearQuery, IReadOnlyList<PayrollItemPeriodDto>>
{
    private readonly IPayrollRunRepository _payrollRunRepository;

    public GetPayrollItemsForFinancialYearQueryHandler(IPayrollRunRepository payrollRunRepository)
    {
        _payrollRunRepository = payrollRunRepository;
    }

    public Task<IReadOnlyList<PayrollItemPeriodDto>> Handle(GetPayrollItemsForFinancialYearQuery request, CancellationToken cancellationToken)
        => _payrollRunRepository.GetCompletedItemsForFinancialYear(request.EmployeeId, request.FinancialYearStartYear, cancellationToken);
}
