using MediatR;

namespace ERP.Modules.Payroll.Application.Payslips.GetPayslip;

public class GetPayslipQueryHandler : IRequestHandler<GetPayslipQuery, PayslipDto?>
{
    private readonly IPayslipReadService _readService;

    public GetPayslipQueryHandler(IPayslipReadService readService)
    {
        _readService = readService;
    }

    public Task<PayslipDto?> Handle(GetPayslipQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployeeAndRun(request.EmployeeId, request.PayrollRunId, cancellationToken);
}
