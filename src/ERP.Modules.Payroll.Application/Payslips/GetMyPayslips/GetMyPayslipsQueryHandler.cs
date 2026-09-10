using MediatR;

namespace ERP.Modules.Payroll.Application.Payslips.GetMyPayslips;

public class GetMyPayslipsQueryHandler : IRequestHandler<GetMyPayslipsQuery, IReadOnlyList<PayslipSummaryDto>>
{
    private readonly IPayslipReadService _readService;

    public GetMyPayslipsQueryHandler(IPayslipReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<PayslipSummaryDto>> Handle(GetMyPayslipsQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
