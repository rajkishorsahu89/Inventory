using MediatR;

namespace ERP.Modules.Payroll.Application.Payslips.GetPayslipsForFinancialYear;

public class GetPayslipsForFinancialYearQueryHandler
    : IRequestHandler<GetPayslipsForFinancialYearQuery, IReadOnlyList<PayslipDto>>
{
    private readonly IPayslipReadService _readService;

    public GetPayslipsForFinancialYearQueryHandler(IPayslipReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<PayslipDto>> Handle(GetPayslipsForFinancialYearQuery request, CancellationToken cancellationToken)
        => _readService.GetAllForEmployeeAndFinancialYear(request.EmployeeId, request.FinancialYearStartYear, cancellationToken);
}
